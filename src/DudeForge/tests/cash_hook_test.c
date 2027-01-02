#define _GNU_SOURCE
#include <stdint.h>
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <assert.h>
#include <math.h>
#include <sys/mman.h>

typedef struct
{
    union { double d; int64_t i; int32_t n; } v;
    uint32_t flags, kind;
} RV;

typedef struct
{
    uint32_t magic, multiplier, count, lastMultiplier;
    double original, credited;
} Control;

typedef RV * (__attribute__((ms_abi)) *Hook)(RV *, RV *);

static int calls;
static const RV *expected_wallet;
static const RV *expected_source;
static int expect_copy;

static double value(const RV *r)
{
    switch (r->kind & 0xffffff)
    {
        case 0: return r->v.d;
        case 7: return r->v.n;
        case 10: return (double)r->v.i;
        default: return NAN;
    }
}

// Emulate the game's original two-argument addition routine. Only the wallet
// changes; the incoming earned amount must retain its original storage.
static RV * __attribute__((ms_abi,noinline)) add(RV *wallet, RV *amount)
{
    assert(wallet == expected_wallet);
    assert((amount != expected_source) == expect_copy);
    calls++;
    double a = value(wallet), b = value(amount);
    if (isfinite(a) && isfinite(b))
    {
        wallet->v.d = a + b;
        wallet->kind = 0;
    }
    return wallet;
}

int main(void)
{
    unsigned char *code = mmap(NULL, 4096, PROT_READ | PROT_WRITE | PROT_EXEC,
        MAP_ANONYMOUS | MAP_PRIVATE, -1, 0);
    assert(code != MAP_FAILED);
    FILE *f = fopen("cash_hook.bin", "rb");
    assert(f);
    assert(fread(code, 1, 4096, f) == 336);
    fclose(f);

    Control c = { 0x46444342, 10, 0, 0, 0, 0 };
    uintptr_t ptr = (uintptr_t)&c;
    memcpy(code + 320, &ptr, 8);
    ptr = (uintptr_t)add;
    memcpy(code + 328, &ptr, 8);
    Hook hook = (Hook)code;
    RV wallet = { .v.d = 100, .kind = 0 };
    RV reward = { .v.d = 5, .flags = 17, .kind = 0 };
    expected_wallet = &wallet;
    expected_source = &reward;

    #define RUN(copy) do { \
        RV before = reward; \
        expect_copy = copy; \
        assert(hook(&wallet, &reward) == &wallet); \
        assert(memcmp(&reward, &before, sizeof(RV)) == 0); \
    } while (0)

    RUN(1);
    assert(wallet.v.d == 150 && c.original == 5 && c.credited == 50);
    assert(c.count == 1 && c.lastMultiplier == 10);
    RUN(1);
    assert(wallet.v.d == 200 && c.count == 2); // no balance compounding

    c.multiplier = 1;
    RUN(0);
    assert(wallet.v.d == 205 && c.count == 3 && c.lastMultiplier == 1);

    c.multiplier = 25;
    reward = (RV){ .v.n = 2, .kind = 7 };
    RUN(1);
    assert(wallet.v.d == 255 && c.count == 4 && c.credited == 50);

    c.multiplier = 1000;
    reward = (RV){ .v.i = 3, .kind = 10 };
    RUN(1);
    assert(wallet.v.d == 3255 && c.count == 5 && c.credited == 3000);

    // Match the game helper's lower-24-bit RValue kind mask.
    reward.kind = 0x0100000a;
    RUN(1);
    assert(wallet.v.d == 6255 && c.count == 6);

    reward = (RV){ .v.d = -5, .kind = 0 };
    RUN(0);
    assert(wallet.v.d == 6250 && c.count == 6);
    reward.v.d = 0;
    RUN(0);
    assert(wallet.v.d == 6250 && c.count == 6);
    reward.v.d = NAN;
    RUN(0);
    assert(wallet.v.d == 6250 && c.count == 6);
    reward.v.d = INFINITY;
    RUN(0);
    assert(wallet.v.d == 6250 && c.count == 6);

    reward.v.d = 1e15;
    RUN(0);
    assert(c.count == 6);
    reward = (RV){ .v.i = 123, .kind = 6 };
    RUN(0);
    assert(c.count == 6);
    reward = (RV){ .v.d = 5, .kind = 0 };
    c.multiplier = 1001;
    RUN(0);
    assert(c.count == 6);
    c.multiplier = 10;
    c.magic = 0;
    RUN(0);
    assert(c.count == 6 && calls == 14);

    munmap(code, 4096);
    puts("PASS: normal wallet credit, ABI, unchanged award source, fixed 1x/10x/25x/1000x, real/int32/int64, no compounding, numeric/overflow guards, diagnostics.");
    return 0;
}

#include <stdio.h>
#include <stdlib.h>
#include <stdint.h>
#include <string.h>
#include <sys/mman.h>
#include <assert.h>
#define ABI __attribute__((ms_abi))
typedef struct
{
    uint64_t val;
    uint32_t flags, kind;
} RV;
typedef RV * (ABI * fn)(void *, void *, RV *, int, RV * *);
uint32_t ctrl[8] =
{
    0x46445544, 10, 0x12345678
};
int calls, releases;
RV * ABI gen(void * a, void * b, RV * out, int n, RV * *args)
{
    assert(a == (void *) 0x1234 && b == (void *) 0x5678);
    if (n == 2)
    {
        assert(args[0]->val == 99 && args[1]->kind == 5);
    }

    out->val = ++calls;
    out->kind = 1;
    return out;
}

void ABI rel(RV * v)
{
    assert(v->kind == 1);
    releases++;
}

int main()
{
    FILE * f = fopen("hook.bin", "rb");
    assert(f);
    unsigned char * mem = mmap(0, 4096, PROT_READ | PROT_WRITE | PROT_EXEC, MAP_PRIVATE | MAP_ANONYMOUS, -1, 0);
    assert(mem != MAP_FAILED);
    size_t n = fread(mem, 1, 4096, f);
    fclose(f);
    assert(n == 336);
    uint64_t pointers[3] =
    {
        (uint64_t) ctrl, (uint64_t) gen, (uint64_t) rel
    };
    memcpy(mem + 0x138, pointers, sizeof pointers);
    fn hook = (fn) mem;
    RV a =
    {
        99, 0, 0
    }, b =
    {
        0, 0, 5
    }, out =
    {
        0, 0, 5
    };
    RV * argv[2] =
    {
        &a, &b
    };
    assert(hook((void *) 0x1234, (void *) 0x5678, &out, 2, argv) == &out);
    assert(calls == 10 && releases == 9 && ctrl[3] == 10 && ctrl[4] == 1 && ctrl[5] == 10 && out.val == 10);
    ctrl[1] = 1;
    hook((void *) 0x1234, (void *) 0x5678, &out, 2, argv);
    assert(calls == 11 && releases == 9 && ctrl[3] == 1 && ctrl[4] == 2 && ctrl[5] == 11);
    ctrl[1] = 0x80000000u | (12u << 10) | 5u;
    for (int i = 0; i < 100; i++)
    {
        int old = calls;
        hook((void *) 0x1234, (void *) 0x5678, &out, 2, argv);
        assert(calls - old >= 5 && calls - old <= 12);
        assert(calls - old == ctrl[3]);
    }

    int prev = calls;
    hook((void *) 0x1234, (void *) 0x5678, &out, 1, argv);
    assert(calls == prev + 1);
    printf("PASS: fixed, disabled, 100 random rolls, fallback, ABI, result and scratch releases; hits=%u, generation calls=%u\n", ctrl[4], ctrl[5]);
}

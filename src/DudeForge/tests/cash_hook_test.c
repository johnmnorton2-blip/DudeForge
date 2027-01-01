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
    union
    {
        double d;
        int64_t i;
        int32_t n;
    } v;
    uint32_t flags, kind;
} RV;
typedef struct
{
    uint32_t magic, mult, count, pad;
    double before, after;
} Control;
typedef RV * (__attribute__((ms_abi)) * Hook)(void *, void *, RV *, int, int, RV * *);
static RV value;
static unsigned dispatch_calls;
static RV * __attribute__((ms_abi, noinline)) dispatch(void * a, void * b, RV * output, int argc, int function, RV * *argv)
{
    assert(a == (void *) 0x1234 && b == (void *) 0x5678);
    assert(argc == 1 && function == 12345 && argv && argv[0] == &value);
    dispatch_calls++;
    *output = *argv[0];
    return output;
}

int main(void)
{
    unsigned char * code = mmap(NULL, 4096, PROT_READ | PROT_WRITE | PROT_EXEC, MAP_ANONYMOUS | MAP_PRIVATE, -1, 0);
    assert(code != MAP_FAILED);
    FILE * f = fopen("cash_hook.bin", "rb");
    assert(f);
    size_t size = fread(code, 1, 4096, f);
    fclose(f);
    assert(size == 192);
    Control c =
    {
        0x46444341, 10, 0, 0, 0, 0
    };
    uintptr_t ptr = (uintptr_t) & c;
    memcpy(code + 176, &ptr, 8);
    ptr = (uintptr_t) dispatch;
    memcpy(code + 184, &ptr, 8);
    Hook hook = (Hook) code;
    RV out;
    RV * args[] =
    {
        &value
    };
    #define RUN() assert(hook((void*)0x1234,(void*)0x5678,&out,1,12345,args)==&out)
    value = (RV)
    {
        .v.d = 5, .flags = 17, .kind = 0
    };
    RUN();
    assert(out.v.d == 50 && out.flags == 17 && c.before == 5 && c.after == 50 && c.count == 1);
    c.mult = 1;
    RUN();
    assert(out.v.d == 5 && c.count == 2);
    c.mult = 25;
    value.v.d = 2;
    RUN();
    assert(out.v.d == 50 && c.count == 3);
    c.mult = 1000;
    value.v.d = 5;
    RUN();
    assert(out.v.d == 5000 && c.count == 4);
    value = (RV)
    {
        .v.n = 2, .kind = 7
    };
    RUN();
    assert(out.kind == 0 && out.v.d == 2000 && c.count == 5);
    value = (RV)
    {
        .v.i = 3, .kind = 10
    };
    RUN();
    assert(out.kind == 0 && out.v.d == 3000 && c.count == 6);
    value = (RV)
    {
        .v.d = -5, .kind = 0
    };
    RUN();
    assert(out.v.d == -5 && c.count == 6);
    value.v.d = 0;
    RUN();
    assert(out.v.d == 0 && c.count == 6);
    value.v.d = NAN;
    RUN();
    assert(isnan(out.v.d) && c.count == 6);
    value.v.d = INFINITY;
    RUN();
    assert(isinf(out.v.d) && c.count == 6);
    value.v.d = 1e15;
    RUN();
    assert(out.v.d == 1e15 && c.count == 6);
    value = (RV)
    {
        .v.i = 123, .kind = 6
    };
    RUN();
    assert(out.kind == 6 && out.v.i == 123 && c.count == 6);
    c.mult = 1001;
    value = (RV)
    {
        .v.d = 5, .kind = 0
    };
    RUN();
    assert(out.v.d == 5 && c.count == 6);
    assert(dispatch_calls == 13);
    puts("Cash hook passed: ABI, argument forwarding, 1x/10x/25x/1000x, numeric kinds, nonpositive/invalid/overflow guards.");
    munmap(code, 4096);
    return 0;
}

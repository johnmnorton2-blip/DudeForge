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
} Control;
static RV * __attribute__((ms_abi, noinline)) copy(RV * dest, RV * src)
{
    *dest = *src;
    return dest;
}

static RV * __attribute__((ms_abi, noinline)) getter(RV * team, int id)
{
    assert(id == 927);
    return team;
}

extern RV * invoke(void * hook, RV * team, RV * dest, RV * source);
__asm__(".text\n.globl invoke\ninvoke:\n push %r15\n sub $32,%rsp\n mov %rsi,%r15\n mov %rdi,%rax\n mov %rcx,%r8\n mov %rdx,%rcx\n mov %r8,%rdx\n call *%rax\n add $32,%rsp\n pop %r15\n ret\n");
static void put64(unsigned char * p, int off, uintptr_t v)
{
    memcpy(p + off, &v, 8);
}

static void put32(unsigned char * p, int off, uint32_t v)
{
    memcpy(p + off, &v, 4);
}

int main(void)
{
    unsigned char * code = mmap(NULL, 4096, PROT_READ | PROT_WRITE | PROT_EXEC, MAP_ANONYMOUS | MAP_PRIVATE, -1, 0);
    assert(code != MAP_FAILED);
    FILE * f = fopen("combat_hook.bin", "rb");
    assert(f);
    assert(fread(code, 1, 4096, f) == 420);
    fclose(f);
    Control c =
    {
        0x46444350, 10, 0, 0
    };
    int id = 927;
    put64(code, 376, (uintptr_t) & c);
    put64(code, 384, (uintptr_t) copy);
    put64(code, 392, (uintptr_t) & id);
    put64(code, 400, (uintptr_t) getter);
    put32(code, 408, 4);
    put32(code, 412, 0);
    put32(code, 416, 8);
    RV team =
    {
        .v.d = 0, .kind = 0
    }, out, src =
    {
        .v.d = 2, .flags = 77, .kind = 0
    };
    #define RUN() assert(invoke(code,&team,&out,&src)==&out)
    RUN();
    assert(out.v.d == 20 && out.flags == 77 && src.v.d == 2 && c.count == 1);
    RUN();
    assert(out.v.d == 20 && c.count == 2);
    // no compounding across refreshes
    team.v.d = 1;
    RUN();
    assert(out.v.d == 2 && c.count == 2);
    team.v.d = NAN;
    RUN();
    assert(out.v.d == 2 && c.count == 2);
    team = (RV)
    {
        .v.n = 0, .kind = 7
    };
    RUN();
    assert(out.v.d == 20 && c.count == 3);
    team = (RV)
    {
        .v.i = 0, .kind = 10
    };
    RUN();
    assert(out.v.d == 20 && c.count == 4);
    team = (RV)
    {
        .v.i = 0, .kind = 3
    };
    RUN();
    assert(out.v.d == 2 && c.count == 4);
    team = (RV)
    {
        .v.d = 0, .kind = 0
    };
    c.mult = 1;
    RUN();
    assert(out.v.d == 2 && c.count == 4);
    c.mult = 5;
    put32(code, 412, 1);
    src.v.d = 0;
    RUN();
    assert(fabs(out.v.d - .8) < 1e-10 && c.count == 5);
    src.v.d = .2;
    RUN();
    assert(fabs(out.v.d - .84) < 1e-10 && c.count == 6);
    src.v.d = 1;
    RUN();
    assert(out.v.d == 1 && c.count == 6);
    c.mult = 2;
    put32(code, 412, 2);
    src.v.d = 8;
    RUN();
    assert(out.v.d == 4 && c.count == 7);
    put32(code, 412, 0);
    src = (RV)
    {
        .v.n = 3, .kind = 7
    };
    RUN();
    assert(out.kind == 0 && out.v.d == 6 && c.count == 8);
    src = (RV)
    {
        .v.d = NAN, .kind = 0
    };
    RUN();
    assert(isnan(out.v.d) && c.count == 8);
    src.v.d = INFINITY;
    RUN();
    assert(isinf(out.v.d) && c.count == 8);
    src.v.d = -1;
    RUN();
    assert(out.v.d == -1 && c.count == 8);
    puts("PASS: friendly-only team guard, enemy pass-through, original copy and ABI, no compounding, damage/heal multiplication, toughness reduction, speed division, invalid-value guards.");
    return 0;
}

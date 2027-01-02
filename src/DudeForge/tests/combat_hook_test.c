#define _GNU_SOURCE
#include <stdint.h>
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <assert.h>
#include <math.h>
#include <sys/mman.h>

typedef struct {
    union { double d; int64_t i; int32_t n; } v;
    uint32_t flags, kind;
} RV;
typedef struct { uint32_t magic, mult, count, pad; } Control;
static RV * __attribute__((ms_abi, noinline)) copy(RV *dest, RV *src) {
    *dest = *src; return dest;
}
// The alternate runtime copy returns the raw value rather than dest.
static uint64_t __attribute__((ms_abi, noinline)) copy_raw(RV *dest, RV *src) {
    *dest = *src; return (uint64_t)src->v.i;
}
static unsigned getter_calls;
static RV * __attribute__((ms_abi, noinline)) getter(RV *team, int id) {
    assert(id == 927); ++getter_calls; return team;
}

extern uintptr_t invoke(void *hook, RV *team15, RV *dest, RV *source, RV *team_si);
__asm__(".text\n.globl invoke\ninvoke:\n push %r15\n push %rsi\n sub $40,%rsp\n mov %rsi,%r15\n mov %r8,%rsi\n mov %rdi,%rax\n mov %rcx,%r8\n mov %rdx,%rcx\n mov %r8,%rdx\n call *%rax\n add $40,%rsp\n pop %rsi\n pop %r15\n ret\n");
static void put64(unsigned char *p, int off, uintptr_t v) { memcpy(p+off,&v,8); }
static void put32(unsigned char *p, int off, uint32_t v) { memcpy(p+off,&v,4); }

int main(void) {
    unsigned char *code=mmap(NULL,4096,PROT_READ|PROT_WRITE|PROT_EXEC,MAP_ANONYMOUS|MAP_PRIVATE,-1,0);
    assert(code!=MAP_FAILED);
    FILE *f=fopen("combat_hook.bin","rb"); assert(f);
    int len=(int)fread(code,1,4096,f); fclose(f);
    assert(len>56&&len<4096);
    int o=len-56;
    uint64_t marker; memcpy(&marker,code+o,8); assert(marker==0x1111111111111111ULL);
    Control c={0x46444351,5,0,0}; int id=927;
    put64(code,o,(uintptr_t)&c); put64(code,o+8,(uintptr_t)copy);
    put64(code,o+16,(uintptr_t)&id); put64(code,o+24,(uintptr_t)getter);
    put32(code,o+32,4); put32(code,o+36,0); put32(code,o+40,8);
    put32(code,o+44,0); put32(code,o+48,10); put32(code,o+52,0);
    RV friendly={.v.d=0,.kind=0},enemy={.v.d=1,.kind=0},out,src={.v.d=2,.flags=77,.kind=0};
    #define SETOP(n) put32(code,o+36,n)
    #define RUN(t,u) invoke(code,t,&out,&src,u)
    #define EXPECT(expected) assert(fabs(out.v.d-(expected))<1e-10)
    assert(RUN(&friendly,&enemy)==(uintptr_t)&out); EXPECT(10); assert(src.v.d==2&&out.flags==77);
    RUN(&friendly,&enemy); EXPECT(10); assert(c.count==2);
    RUN(&enemy,&friendly); EXPECT(2); assert(c.count==2);
    friendly.v.d=NAN; RUN(&friendly,&enemy); EXPECT(2);
    friendly=(RV){.v.n=0,.kind=7}; RUN(&friendly,&enemy); EXPECT(10);
    friendly=(RV){.v.i=0,.kind=10}; RUN(&friendly,&enemy); EXPECT(10);
    friendly=(RV){.v.d=0,.kind=0};
    c.mult=1; RUN(&friendly,&enemy); EXPECT(2);
    c.mult=11; RUN(&friendly,&enemy); EXPECT(2);
    c.mult=5; SETOP(1); src.v.d=.2; RUN(&friendly,&enemy); EXPECT(.84);
    src.v.d=0; RUN(&friendly,&enemy); EXPECT(.8);
    src.v.d=1; RUN(&friendly,&enemy); EXPECT(1);
    SETOP(2); src.v.d=8; RUN(&friendly,&enemy); EXPECT(1.6);
    SETOP(3); src.v.d=.2; RUN(&friendly,&enemy); EXPECT(1.0/1.8);
    src.v.d=0; RUN(&friendly,&enemy); EXPECT(0);
    src.v.d=1; RUN(&friendly,&enemy); EXPECT(1);
    src.v.d=1.5; RUN(&friendly,&enemy); EXPECT(1.5);
    SETOP(0); src=(RV){.v.n=3,.kind=7}; RUN(&friendly,&enemy); EXPECT(15); assert(out.kind==0);
    src=(RV){.v.i=9,.kind=10}; RUN(&friendly,&enemy); EXPECT(45);
    src=(RV){.v.d=NAN,.kind=0}; RUN(&friendly,&enemy); assert(isnan(out.v.d));
    src.v.d=INFINITY; RUN(&friendly,&enemy); assert(isinf(out.v.d));
    src.v.d=-1; RUN(&friendly,&enemy); EXPECT(-1);
    src.v.d=1e12; RUN(&friendly,&enemy); EXPECT(1e12);
    // Base-stat path: use RSI, not R15, and preserve the original raw return.
    put64(code,o+8,(uintptr_t)copy_raw); put32(code,o+44,1);
    src.v.d=2; assert(RUN(&enemy,&friendly)==(uintptr_t)src.v.i); EXPECT(10);
    RUN(&friendly,&enemy); EXPECT(2);
    put32(code,o+48,2); RUN(&enemy,&friendly); EXPECT(4);
    put32(code,o+48,10); SETOP(5); src.v.d=3; RUN(&enemy,&friendly); EXPECT(15);
    // Roster-only stat template and KO duration paths.
    put32(code,o+44,2); unsigned calls=getter_calls;
    src.v.d=123; RUN(NULL,NULL); EXPECT(615); assert(getter_calls==calls);
    SETOP(6); src.v.d=3; RUN(NULL,NULL); EXPECT(1);
    c.mult=2; RUN(NULL,NULL); EXPECT(2);
    src.v.d=0; RUN(NULL,NULL); EXPECT(0);
    c.mult=1; src.v.d=3; RUN(NULL,NULL); EXPECT(3);
    assert(getter_calls==calls);
    // Independent stat configurations: a second copy of the same executable
    // hook has its own control block. Changing one multiplier does not change
    // the other (e.g. Attack power and extra DPS ability scaling).
    unsigned char *other=mmap(NULL,4096,PROT_READ|PROT_WRITE|PROT_EXEC,
        MAP_ANONYMOUS|MAP_PRIVATE,-1,0);
    assert(other!=MAP_FAILED);
    put64(code,o+8,(uintptr_t)copy); put32(code,o+44,0);
    SETOP(0); c.mult=4;
    memcpy(other,code,len);
    Control independent={0x46444351,2,0,0};
    put64(other,o,(uintptr_t)&independent);
    src.v.d=3;
    RUN(&friendly,&enemy); EXPECT(12);
    invoke(other,&friendly,&out,&src,&enemy); EXPECT(6);
    c.mult=1;
    RUN(&friendly,&enemy); EXPECT(3);
    invoke(other,&friendly,&out,&src,&enemy); EXPECT(6);
    invoke(other,&enemy,&out,&src,&friendly); EXPECT(3);
    assert(independent.count==2);
    munmap(other,4096);
    puts("PASS: both copy ABIs, friendly and enemy guards, roster-only paths, all stat operations, caps, invalid inputs, reset, independent control blocks and non-compounding.");
    return 0;
}

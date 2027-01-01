.intel_syntax noprefix
.text
.global combat_hook
combat_hook:
    # Exact call sites in realtime_stats_refresh; r15 is the combatant.
    # Run the ORIGINAL RValue copy first, preserving its result.
    sub rsp, 0x48
    mov [rsp+0x20], rcx
    call QWORD PTR [rip+copy_ptr]
    mov [rsp+0x28], rax
    mov r10, [rip+control_ptr]
    mov ecx, DWORD PTR [rip+config_offset]
    mov r11d, [r10+rcx]
    cmp r11d, 1
    jbe finish
    cmp r11d, 1000
    ja finish
    mov [rsp+0x30], r11d
    # Query the runtime's team property using its existing virtual getter.
    test r15, r15
    jz finish
    mov rcx, r15
    mov rdx, [rip+team_id_ptr]
    mov edx, [rdx]
    call QWORD PTR [rip+getter_ptr]
    test rax, rax
    jz finish
    mov ecx, [rax+12]
    cmp ecx, 0
    je team_real
    cmp ecx, 7
    je team_int32
    cmp ecx, 10
    jne finish
    cmp QWORD PTR [rax], 0
    jne finish
    jmp friendly
team_int32:
    cmp DWORD PTR [rax], 0
    jne finish
    jmp friendly
team_real:
    xorpd xmm1, xmm1
    ucomisd xmm1, QWORD PTR [rax]
    jp finish
    jne finish
friendly:
    mov rax, [rsp+0x20]
    cmp rax, [rsp+0x28]
    jne finish
    mov ecx, [rax+12]
    cmp ecx, 0
    je numeric_real
    cmp ecx, 7
    je numeric32
    cmp ecx, 10
    jne finish
    cvtsi2sd xmm0, QWORD PTR [rax]
    jmp numeric
numeric32:
    cvtsi2sd xmm0, DWORD PTR [rax]
    jmp numeric
numeric_real:
    movsd xmm0, QWORD PTR [rax]
numeric:
    xorpd xmm1, xmm1
    ucomisd xmm0, xmm1
    jp finish
    jb finish
    mov r11d, [rsp+0x30]
    cvtsi2sd xmm1, r11d
    mov edx, DWORD PTR [rip+operation]
    cmp edx, 1
    je durability
    cmp edx, 2
    je divide
    mulsd xmm0, xmm1
    jmp validate
durability:
    # Toughness is a fraction of damage removed, not health.
    # Keep 1-(1-original)/multiplier in the game's normal 0..1 range.
    movsd xmm2, QWORD PTR [rip+one]
    ucomisd xmm0, xmm2
    jae finish
    subsd xmm2, xmm0
    divsd xmm2, xmm1
    movsd xmm0, QWORD PTR [rip+one]
    subsd xmm0, xmm2
    jmp validate
divide:
    divsd xmm0, xmm1
validate:
    ucomisd xmm0, QWORD PTR [rip+maximum]
    jp finish
    ja finish
    movsd QWORD PTR [rax], xmm0
    mov DWORD PTR [rax+12], 0
    mov r10, [rip+control_ptr]
    mov ecx, DWORD PTR [rip+counter_offset]
    lock inc DWORD PTR [r10+rcx]
finish:
    mov rax, [rsp+0x28]
    add rsp, 0x48
    ret
.balign 8
one: .double 1.0
maximum: .double 1000000000000.0
control_ptr: .quad 0x1111111111111111
copy_ptr: .quad 0x2222222222222222
team_id_ptr: .quad 0x3333333333333333
getter_ptr: .quad 0x4444444444444444
config_offset: .long 0x55555555
operation: .long 0x66666666
counter_offset: .long 0x77777777

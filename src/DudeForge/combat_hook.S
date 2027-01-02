.intel_syntax noprefix
.text
.global combat_hook
combat_hook:
    # Verified final stat copies in realtime and base-stat refresh.
    # r15 is realtime self; rsi is base-refresh self.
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
    cmp r11d, 10
    ja finish
    mov ecx, DWORD PTR [rip+factor_cap]
    cmp r11d, ecx
    cmova r11d, ecx
    mov [rsp+0x30], r11d
    # Roster-specific call sites: dude_knock_out gets its target via dude_get;
    # the Max HP path recalculates Dude stat templates from their source stats.
    # They operate on roster structures, not teams on the battlefield.
    cmp DWORD PTR [rip+alternate_copy], 2
    je friendly
    # Query the runtime's team property using its existing virtual getter.
    mov rcx, r15
    cmp DWORD PTR [rip+alternate_copy], 0
    cmovne rcx, rsi
    test rcx, rcx
    jz finish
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
    # ccf90 returns dest; ccdc0 copies into the provided destination but returns
    # a raw numeric payload. Both verified sites have a fresh destination.
    cmp DWORD PTR [rip+alternate_copy], 0
    jne read_number
    cmp rax, [rsp+0x28]
    jne finish
read_number:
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
    ucomisd xmm0, QWORD PTR [rip+maximum]
    ja finish
    mov r11d, [rsp+0x30]
    cvtsi2sd xmm1, r11d
    mov edx, DWORD PTR [rip+operation]
    cmp edx, 1
    je durability
    cmp edx, 2
    je divide
    cmp edx, 3
    je odds
    cmp edx, 5
    je target_count
    cmp edx, 6
    je rounds_down
    mulsd xmm0, xmm1
    jmp validate
odds:
    # p' = M*p / (1-p+M*p). Preserves zero and never exceeds 100%.
    movsd xmm2, QWORD PTR [rip+one]
    ucomisd xmm0, xmm2
    jae finish
    subsd xmm2, xmm0
    mulsd xmm0, xmm1
    addsd xmm2, xmm0
    divsd xmm0, xmm2
    jmp validate
target_count:
    # Retain integral target count or rounded HP.
    mulsd xmm0, xmm1
    roundsd xmm0, xmm0, 3
    jmp validate
rounds_down:
    # Divide KO duration, rounding up to preserve at least one round for a
    # positive duration. Zero stays zero; no roster counters are modified.
    divsd xmm0, xmm1
    roundsd xmm0, xmm0, 2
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

alternate_copy: .long 0x88888888
factor_cap: .long 0x99999999
reserved: .long 0xaaaaaaaa

.intel_syntax noprefix
.text
.global cash_hook
cash_hook:
    # This hook replaces only the ordinary battle payout's wallet-add call.
    # RCX = wallet RValue; RDX = earned cash RValue.
    # Do not scale the wallet itself or mutate the game's source reward.
    test rcx, rcx
    jz pass
    test rdx, rdx
    jz pass
    cmp rcx, rdx
    je pass

    mov r10, QWORD PTR [rip+control_ptr]
    cmp DWORD PTR [r10], 0x46444342
    jne pass
    mov r11d, DWORD PTR [r10+4]
    cmp r11d, 1
    jb pass
    cmp r11d, 1000
    ja pass

    # GameMaker's numeric-kind mask matches the original add helper.
    mov eax, DWORD PTR [rcx+12]
    and eax, 0xffffff
    cmp eax, 0
    je read_amount
    cmp eax, 7
    je read_amount
    cmp eax, 10
    jne pass

read_amount:
    mov eax, DWORD PTR [rdx+12]
    and eax, 0xffffff
    cmp eax, 0
    je real_amount
    cmp eax, 7
    je int32_amount
    cmp eax, 10
    jne pass
    cvtsi2sd xmm0, QWORD PTR [rdx]
    jmp validate
int32_amount:
    cvtsi2sd xmm0, DWORD PTR [rdx]
    jmp validate
real_amount:
    movsd xmm0, QWORD PTR [rdx]

validate:
    xorpd xmm1, xmm1
    ucomisd xmm0, xmm1
    jbe pass
    cvtsi2sd xmm1, r11d
    mulsd xmm1, xmm0
    ucomisd xmm1, QWORD PTR [rip+maximum]
    ja pass
    jp pass

    # Win64 stack alignment and 32-byte shadow space.
    # Store a private numeric RValue and diagnostics across the original call.
    sub rsp, 0x58
    movsd QWORD PTR [rsp+0x30], xmm0
    movsd QWORD PTR [rsp+0x38], xmm1
    mov DWORD PTR [rsp+0x40], r11d
    mov QWORD PTR [rsp+0x48], rcx
    cmp r11d, 1
    je invoke
    movups xmm2, XMMWORD PTR [rdx]
    movups XMMWORD PTR [rsp+0x20], xmm2
    movsd QWORD PTR [rsp+0x20], xmm1
    mov DWORD PTR [rsp+0x2c], 0
    lea rdx, [rsp+0x20]

invoke:
    call QWORD PTR [rip+original_ptr]

    # Acknowledge a payout only after the game's wallet-add routine returns.
    cmp rax, QWORD PTR [rsp+0x48]
    jne finish
    mov r10, QWORD PTR [rip+control_ptr]
    mov r11d, DWORD PTR [rsp+0x40]
    movsd xmm0, QWORD PTR [rsp+0x30]
    movsd xmm1, QWORD PTR [rsp+0x38]
    movsd QWORD PTR [r10+16], xmm0
    movsd QWORD PTR [r10+24], xmm1
    mov DWORD PTR [r10+12], r11d
    lock inc DWORD PTR [r10+8]

finish:
    add rsp, 0x58
    ret

pass:
    jmp QWORD PTR [rip+original_ptr]

.balign 8
maximum: .double 9007199254740992.0
control_ptr: .quad 0x1111111111111111
original_ptr: .quad 0x2222222222222222

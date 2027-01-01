.intel_syntax noprefix
.text
.global cash_hook
cash_hook:
    # Forward all six arguments to the original GameMaker builtin dispatcher.
    sub rsp, 0x38
    mov rax, [rsp+0x60]
    mov [rsp+0x20], rax
    mov rax, [rsp+0x68]
    mov [rsp+0x28], rax
    call QWORD PTR [rip+original_ptr]
    add rsp, 0x38
    test rax, rax
    jz done
    mov r10, [rip+control_ptr]
    mov r11d, [r10+4]
    cmp r11d, 1
    jb done
    cmp r11d, 1000
    ja done
    mov ecx, [rax+12]
    cmp ecx, 0
    je real_value
    cmp ecx, 7
    je int_value
    cmp ecx, 10
    jne done
    cvtsi2sd xmm0, QWORD PTR [rax]
    jmp numeric
int_value:
    cvtsi2sd xmm0, DWORD PTR [rax]
    jmp numeric
real_value:
    movsd xmm0, QWORD PTR [rax]
numeric:
    xorpd xmm1, xmm1
    ucomisd xmm0, xmm1
    jbe done
    cvtsi2sd xmm1, r11d
    mulsd xmm1, xmm0
    ucomisd xmm1, QWORD PTR [rip+maximum]
    ja done
    jp done
    movsd QWORD PTR [r10+16], xmm0
    movsd QWORD PTR [r10+24], xmm1
    cmp r11d, 1
    je count
    # Convert a numeric integer result to a real if needed; preserve flags.
    movsd QWORD PTR [rax], xmm1
    mov DWORD PTR [rax+12], 0
count:
    lock inc DWORD PTR [r10+8]
done:
    ret
.balign 8
maximum: .double 9007199254740992.0
control_ptr: .quad 0x1111111111111111
original_ptr: .quad 0x2222222222222222

.intel_syntax noprefix
.text
.global start
start:
    # Only standard two-argument recruit generation.
    cmp r9d,2
    jne fallback
    cmp qword ptr [rsp+0x28],0
    je fallback
    push rbx
    push rsi
    push rdi
    push r12
    push r13
    push r14
    push r15
    sub rsp,0x80
    mov r12,rcx
    mov r13,rdx
    mov r14,r8
    mov r15d,r9d
    mov rdi,[rsp+0xe0] # original RValue** (entry rsp + 0x28)
    mov rsi,[rip+ptr_control]
    mov eax,[rsi+4]
    mov ebx,eax
    and ebx,1023
    test eax,0x80000000
    jz checked
    shr eax,10
    and eax,1023
    sub eax,ebx
    js checked
    inc eax
    mov ecx,eax
    mov eax,[rsi+8]
    mov edx,eax
    shl edx,13
    xor eax,edx
    mov edx,eax
    shr edx,17
    xor eax,edx
    mov edx,eax
    shl edx,5
    xor eax,edx
    mov [rsi+8],eax
    xor edx,edx
    div ecx
    add ebx,edx
checked:
    cmp ebx,1
    jae check_upper
    mov ebx,1
check_upper:
    cmp ebx,1000
    jbe count
    mov ebx,1000
count:
    mov [rsi+12],ebx
    lock inc dword ptr [rsi+16]
    # dude_generate clones argv into its own array before consuming it.
    # Keep caller's original argv; discard the intermediate result safely.
    cmp ebx,1
    jbe final_call
extra_loop:
    xor eax,eax
    mov [rsp+0x60],rax
    mov [rsp+0x68],rax
    mov dword ptr [rsp+0x6c],5
    mov [rsp+0x20],rdi
    mov rcx,r12
    mov rdx,r13
    lea r8,[rsp+0x60]
    mov r9d,r15d
    call qword ptr [rip+ptr_generate]
    lock inc dword ptr [rsi+20]
    # Match game's RValue release test before discarding the scratch return.
    mov ecx,[rsp+0x6c]
    and ecx,31
    mov eax,1
    shl eax,cl
    test al,0x46
    jz after_release
    lea rcx,[rsp+0x60]
    call qword ptr [rip+ptr_release]
after_release:
    dec ebx
    cmp ebx,1
    ja extra_loop
final_call:
    mov [rsp+0x20],rdi
    mov rcx,r12
    mov rdx,r13
    mov r8,r14
    mov r9d,r15d
    call qword ptr [rip+ptr_generate]
    lock inc dword ptr [rsi+20]
    add rsp,0x80
    pop r15
    pop r14
    pop r13
    pop r12
    pop rdi
    pop rsi
    pop rbx
    ret
fallback:
    jmp qword ptr [rip+ptr_generate]
.balign 8
ptr_control: .quad 0x1111111111111111
ptr_generate: .quad 0x2222222222222222
ptr_release: .quad 0x4444444444444444

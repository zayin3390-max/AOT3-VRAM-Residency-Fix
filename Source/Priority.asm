OPTION CASEMAP:NONE
; AOT3 26917873, x64. Called only after successful ID3D12Heap::GetDesc.
; RCX = device, RAX = returned D3D12_HEAP_DESC, RBX = game heap record.
; The unwrap path always copies SizeInBytes and returns the same record.
EXTERN Device1IID:BYTE
PUBLIC PreferDefault
.code
PreferDefault PROC FRAME
    sub rsp,38h
    .allocstack 38h
    .endprolog
    mov rdx,[rax]
    mov [rbx+18h],rdx
    cmp rdx,10000000h             ; exactly 256 MiB
    jne done
    cmp dword ptr [rax+8],1       ; D3D12_HEAP_TYPE_DEFAULT
    jne done
    mov edx,[rax+28h]
    or edx,800h                   ; GetDesc may omit CREATE_NOT_RESIDENT
    cmp edx,8c0h                  ; ALLOW_ONLY_BUFFERS
    je eligible
    cmp edx,844h                  ; ALLOW_ONLY_NON_RT_DS_TEXTURES
    jne done
eligible:
    mov rax,[rcx]
    lea rdx,Device1IID
    lea r8,[rsp+20h]
    call qword ptr [rax]          ; device->QueryInterface
    test eax,eax
    js done
    mov rcx,[rsp+20h]
    mov rax,[rcx]
    mov edx,1
    mov r8,rbx                    ; record starts with ID3D12Heap*
    mov dword ptr [rsp+28h],0a0010000h
    lea r9,[rsp+28h]
    call qword ptr [rax+170h]     ; ID3D12Device1::SetResidencyPriority
    mov rcx,[rsp+20h]
    mov rax,[rcx]
    call qword ptr [rax+10h]      ; Release
done:
    mov rax,rbx
    add rsp,38h
    ret
PreferDefault ENDP
END

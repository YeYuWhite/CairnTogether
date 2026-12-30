using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#if CAIRN
using Il2CppInterop.Runtime;
#endif

namespace TeamChat {
    // Input actions are suspended, leaving keyboard text and IME events available.
    internal sealed class ChatInput {
        readonly List<InputAction> suspended = new List<InputAction>();
        Keyboard keyboard;
        bool restoreIme;
        IMECompositionMode priorMode;
        bool legacy;
        void EnableIme() {
            if(legacy) UnityEngine.Input.imeCompositionMode=IMECompositionMode.On;
            keyboard.SetIMEEnabled(true);
        }
        string draft = "", composition = "";
        int compositionFrame = -10;
        float repeatAt;
#if CAIRN
        Il2CppSystem.Action<InputEventPtr,InputDevice> textHandler;
        // IL2CPP marshals Action<char> through a single-byte callback. TextEvent
        // preserves the full Unicode code point while the composer has focus.
        unsafe void OnTextEvent(InputEventPtr e,InputDevice device) {
            if(!Active || !Application.isFocused || device==null || device.deviceId!=keyboard.deviceId ||
               !e.valid) return;
            // Avoid IL2CPP marshaling the fixed-size composition buffer by value.
            if((int)e.type==IMECompositionEvent.Type) {
                int header=sizeof(InputEvent)+sizeof(int);
                if(e.sizeInBytes<header) return;
                var ptr=(IMECompositionEvent*)e.ToPointer();
                int n=ptr->compositionString.size;
                if(n>=0 && n<=IMECompositionEvent.kIMECharBufferSize && header+2*n<=e.sizeInBytes)
                    SetComposition(new string((char*)&ptr->compositionString.buffer,0,n));
                return;
            }
            if((int)e.type!=TextEvent.Type || e.sizeInBytes<sizeof(TextEvent)) return;
            int code=TextEvent.From(e)->character;
            if(code>=0 && code<=0xffff) InputChar((char)code);
            else if(code>0xffff && code<=0x10ffff && draft.Length<=ChatText.Limit-2) draft+=char.ConvertFromUtf32(code);
        }
#else
        Action<char> textHandler;
        Action<IMECompositionString> imeHandler;
#endif
        public bool Active => keyboard != null;
        public string Display => draft + composition + "│";
        void InputChar(char c) {
            if (Active && !char.IsControl(c) && draft.Length < ChatText.Limit) draft += c;
        }
        #if !CAIRN
        void Compose(IMECompositionString value) => SetComposition(value.ToString() ?? "");
#endif
        void SetComposition(string next) {
            if (!Active) return;
            if (composition.Length > 0 || next.Length > 0) compositionFrame = Time.frameCount;
            composition=next;
        }
        void Suspend() {
            var actions = InputSystem.ListEnabledActions();
            for (int i=0;i<actions.Count;i++) {
                var action = actions[i];
                if (!action.enabled) continue;
                action.Disable();
                if (!suspended.Contains(action)) suspended.Add(action);
            }
        }
        void Begin(Keyboard k) {
            keyboard=k;
            restoreIme=k.imeSelected != null && k.imeSelected.isPressed;
#if CAIRN
            textHandler = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<InputEventPtr,InputDevice>>(new Action<InputEventPtr,InputDevice>(OnTextEvent));
            InputSystem.onEvent += textHandler;
#else
            textHandler=InputChar;
            imeHandler=Compose;
            k.onTextInput += textHandler;
            k.onIMECompositionChange += imeHandler;
#endif
            try { priorMode=UnityEngine.Input.imeCompositionMode; legacy=true; }
            catch(Exception) { legacy=false; }
            EnableIme();
            k.SetIMECursorPosition(new Vector2(32,Screen.height*.59f-60));
            Suspend();
        }
        public void Close() {
            var k=keyboard;
            keyboard=null;
            draft=composition="";
            compositionFrame=-10;
            if (k!=null) {
#if CAIRN
                try { if(textHandler!=null) InputSystem.onEvent -= textHandler; } catch(Exception e) { Debug.LogWarning(e.Message); }
#else
                try { if(textHandler!=null) k.onTextInput -= textHandler; } catch(Exception e) { Debug.LogWarning(e.Message); }
                try { if(imeHandler!=null) k.onIMECompositionChange -= imeHandler; } catch(Exception e) { Debug.LogWarning(e.Message); }
#endif
                try { if(legacy) UnityEngine.Input.imeCompositionMode=priorMode; k.SetIMEEnabled(restoreIme); } catch(Exception e) { Debug.LogWarning(e.Message); }
            }
            textHandler=null;
#if !CAIRN
            imeHandler=null;
#endif
            foreach(var a in suspended) try { a.Enable(); } catch(Exception e) { Debug.LogWarning(e.Message); }
            suspended.Clear();
        }
        public void Tick(bool allowed, Action<string> send) {
            var k=Keyboard.current;
            if(!allowed || !Application.isFocused || k==null || (Active && keyboard!=k)) {
                if(Active) Close();
                return;
            }
            bool enter=k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            if(!Active) { if(enter) Begin(k); return; }
            Suspend();
            EnableIme();
            if(composition.Length!=0 || Time.frameCount-compositionFrame<=1) return;
            if(k.escapeKey.wasPressedThisFrame) { Close(); return; }
            if(enter) {
                string text=ChatText.Clean(draft);
                Close();
                if(text.Length!=0) send(text);
                return;
            }
            bool first=k.backspaceKey.wasPressedThisFrame;
            if(first || (k.backspaceKey.isPressed && Time.unscaledTime>=repeatAt)) {
                draft=ChatText.Backspace(draft);
                repeatAt=Time.unscaledTime+(first?.4f:.05f);
            }
        }
    }
}

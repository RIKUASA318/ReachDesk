"""Local Windows target. Only input events received by its window can create evidence."""
import sys
import tkinter as tk
from pathlib import Path
out=Path(sys.argv[1])
root=tk.Tk()
root.title('ReachDesk · Input verification')
root.configure(bg='#0f766e')
root.attributes('-fullscreen',True)
root.attributes('-topmost',True)
tk.Label(root,text='ReachDesk',bg='#0f766e',fg='white',font=('Segoe UI',42)).pack(pady=60)
label=tk.Label(root,text='Windows input verification',bg='#0f766e',fg='white',font=('Segoe UI',24))
label.pack()
typed=''
def click(event):
    (out/'remote-click').touch()
def key(event):
    global typed
    if event.char and event.char.isalnum():
        typed+=event.char
        (out/'input.txt').write_text(typed)
        label.configure(text=typed)
root.bind_all('<Button-1>',click)
root.bind_all('<KeyPress>',key)
root.focus_force()
root.mainloop()

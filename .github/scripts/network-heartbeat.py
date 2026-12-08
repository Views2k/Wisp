"""Independent CI connectivity control. After startup it touches no test files."""
import ctypes
from ctypes import wintypes
import json
import os
import re
import time
import urllib.request

run=os.environ["GITHUB_RUN_ID"]
lane=os.environ["TRACE_RUNNER"]
sha=os.environ["GITHUB_SHA"]
assert os.environ["GITHUB_REPOSITORY"]=="Views2k/Wisp" and os.environ["GITHUB_REF_NAME"]=="investigate/installer-upgrade-228-dec07"
assert re.fullmatch(r"(?:graceful|forced)-[12]",lane) and run.isdigit() and re.fullmatch(r"[0-9a-f]{40}",sha)
token=os.environ.pop("TRACE_TOKEN")
win=ctypes.WinDLL("kernel32",use_last_error=True)
win.CreateEventW.argtypes=[ctypes.c_void_p,wintypes.BOOL,wintypes.BOOL,wintypes.LPCWSTR]
win.CreateEventW.restype=wintypes.HANDLE
win.WaitForSingleObject.argtypes=[wintypes.HANDLE,wintypes.DWORD]
win.WaitForSingleObject.restype=wintypes.DWORD
win.CloseHandle.argtypes=[wintypes.HANDLE]
event=win.CreateEventW(None,True,False,"Local\\WispInstallerHeartbeat-"+run+"-"+lane)
if not event: raise OSError("Heartbeat event was not created.")
start=time.monotonic()
try:
    while time.monotonic()-start<570:
        done=win.WaitForSingleObject(event,0)==0
        label="control finished" if done else "network control alive "+str(int(time.monotonic()-start))+"s"
        body=json.dumps({"state":"success" if done else "pending","context":"installer-alive/"+run+"/"+lane,"description":label,
                         "target_url":"https://github.com/Views2k/Wisp/actions/runs/"+run}).encode()
        req=urllib.request.Request("https://api.github.com/repos/Views2k/Wisp/statuses/"+sha,data=body,
            headers={"Authorization":"Bearer "+token,"Content-Type":"application/json","User-Agent":"Wisp-Installer-Check"})
        try:
            with urllib.request.urlopen(req,timeout=4): pass
        except OSError: pass
        if done: break
        win.WaitForSingleObject(event,12000)
finally:
    win.CloseHandle(event)

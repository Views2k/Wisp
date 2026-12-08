"""Record only allowlisted canary checkpoints on the disposable diagnostic commit."""
import json
import os
from pathlib import Path
import re
import time
import urllib.request

root = Path("outputs/installer-lifecycle")
root.mkdir(parents=True, exist_ok=True)
token = os.environ.pop("TRACE_TOKEN")
commit = os.environ["GITHUB_SHA"]
runner = os.environ["TRACE_RUNNER"]
assert os.environ["GITHUB_REPOSITORY"]=="Views2k/Wisp" and os.environ["GITHUB_REF_NAME"]=="investigate/installer-upgrade-228-dec07"
assert re.fullmatch(r"(?:graceful|forced)-[12]",runner)
assert re.fullmatch("[a-f0-9]{40}",commit)
url = "https://api.github.com/repos/Views2k/Wisp/statuses/"+commit
context = "installer-trace/"+os.environ["GITHUB_RUN_ID"]+"/"+runner
run_link = "https://github.com/Views2k/Wisp/actions/runs/"+os.environ["GITHUB_RUN_ID"]
def post(label,state="pending"):
    body=json.dumps({"state":state,"context":context,"description":label[:140],"target_url":run_link}).encode()
    req=urllib.request.Request(url, data=body, headers={"Authorization":"Bearer "+token,"Accept":"application/vnd.github+json","Content-Type":"application/json","User-Agent":"Wisp-Installer-Check"})
    with urllib.request.urlopen(req,timeout=4) as response:
        if response.status!=201: raise RuntimeError("status upload failed")
labels = {"boot","validated","fresh setup","fresh end","upgrade setup","upgrade end","all complete","job failed","before worker start","worker start returned","worker assigned","worker handshake sent","worker wait ended","job close requested","job close returned","input received","paths prepared","firewall profiles","firewall create","firewall verified","firewall remove","firewall removed","ready wait","ready signalled","close window","wait parent exit","returned parent exit","wait updater exit","returned updater exit","find restarted app","cleanup entered","cleanup children","cleanup paths","cleanup returned","startup script","load job code","job code loaded"}
sub = {"Fresh installer canary","First-run Wisp Setup","In-place update canary","Published upgrade canary","Manual reinstall canary","Uninstaller canary"}
state = {"started","launch returned","before process wait","completed","window detected","close requested","parent launch started","parent launch returned","parent window detected","digest check started","digest rejected","handoff started","parent exited","application restarted"}
native = {"restart-manager-registering-files","restart-manager-resources-ready","restart-manager-query-started","restart-manager-query-completed","restart-manager-query-failed","restart-manager-no-applications","restart-manager-application-wisp","restart-manager-application-wisp-updater","restart-manager-application-found","installation-started","installation-succeeded","setup-deinitializing"}
def safe(label):
    if re.fullmatch(r"probe [1-8] (?:begin|end)",label): return True
    if label in {"second fresh","second upgrade","second end"}: return True
    if label in {"restarted graceful close","restarted graceful exit","restarted forced close","restarted forced exit"}: return True
    if label in labels: return True
    pieces=label.split("|")
    return len(pieces)==2 and pieces[0] in sub and (pieces[1] in state or pieces[1].removeprefix("native stage observed: ") in native)
post("starting stage recorder")
(root/"recorder-ready").touch()
last="boot"
sent=time.monotonic()
offset=0
event_offset=0
event=""
phase=""
deadline=sent+9*60
while time.monotonic()<deadline:
    path=root/"trace.log"
    if path.exists():
        try:
            with path.open("rb") as f:
                f.seek(offset); block=f.read(128*1024)
            complete=block.rpartition(b"\n")
            if complete[1]:
                for b in complete[0].splitlines():
                    fields=b.decode("ascii",errors="ignore").strip().split("\t",1)
                    if len(fields)==2 and re.fullmatch(r"\d{2}:\d{2}:\d{2}\.\d{3}",fields[0]) and safe(fields[1]):
                        last=fields[0]+" "+fields[1]
                        if fields[1] in {"restarted graceful close","restarted graceful exit","restarted forced close","restarted forced exit","Manual reinstall canary|started"}:
                            try: post(last)
                            except (OSError,RuntimeError): pass
                        if fields[1] in {"fresh setup","upgrade setup","second fresh","second upgrade"}:
                            phase={"fresh setup":"F1","upgrade setup":"U1","second fresh":"F2","second upgrade":"U2"}[fields[1]]
                offset+=len(complete[0])+1
        except OSError:
            pass
    now=time.monotonic()
    try:
        with (root/"events.log").open("rb") as f:
            f.seek(event_offset); events=f.read(32768).rpartition(b"\n")
        if events[1]:
            for b in events[0].splitlines():
                val=b.decode("ascii",errors="ignore").strip()
                if re.fullmatch(r"\d{2}:\d{2}:\d{2}\.\d{3} (?:app|helper|setup|setup-tmp|uninstaller|windows-error-report|(?:own|other)-(?:worker|listener)) (?:start|end)(?: 0x[0-9a-fA-F]{1,8})?",val):
                    event=val
                    if " own-" in val:
                        try: post("CI ancestor " + val)
                        except (OSError,RuntimeError): pass
            event_offset+=len(events[0])+1
    except OSError:
        pass
    message=(phase+" "+last+"; "+event).strip()
    terminal=last.endswith(" all complete") or last.endswith(" job failed")
    if (message != globals().get("previous") and (terminal or now-sent>=4.5)) or now-sent>=12:
        try:
            post(message,"success" if last.endswith(" all complete") else "failure" if terminal else "pending")
            sent=now; previous=message
            if terminal: (root/"recorder-finished").touch(); break
        except (OSError,RuntimeError):
            time.sleep(1)
    time.sleep(.09)

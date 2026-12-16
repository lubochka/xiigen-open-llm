"""One fixed attempt: prepare, two small builds, A, B, compare. No retry."""
import datetime, json, os, pathlib, shutil, subprocess, sys, time
HOST = pathlib.Path("C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/JSON-OPTIONS-REUSE-01/host")
REPO = pathlib.Path("C:/Projects/llm_mvp_core")
OUT = pathlib.Path("C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/JO1/a001")
LEGACY = pathlib.Path("C:/xi/e/jo1")
PYTHON = pathlib.Path("C:/Python314/python.exe")
STAGING = HOST / "attempt-jo1"
if os.name != "nt" or not PYTHON.is_file():
    raise SystemExit("BLOCKED_ENVIRONMENT: assigned Windows Python C:/Python314/python.exe unavailable.")
if pathlib.Path(sys.executable).resolve() != PYTHON.resolve():
    raise SystemExit("BLOCKED_ENVIRONMENT: invoke only the assigned C:/Python314/python.exe.")
if OUT.exists() or STAGING.exists() or LEGACY.exists():
    raise SystemExit("BLOCKED_EXISTING_OUTPUT: preserve execution root/staging; no overwrite or retry.")
if not (HOST / "prepare.py").is_file() or not (HOST / "Program.cs").is_file() or not (HOST / "compare.py").is_file():
    raise SystemExit("BLOCKED_PREPARATION: authored files missing in the exact HOST.")
STAGING.mkdir(parents=True)
with (STAGING/"execution.claim").open("xb") as claim:
    claim.write(b"JSON-OPTIONS-REUSE-01; one attempt; no retry")
receipts = []
native_starts = 0
def utc():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()
def save_receipts(status):
    payload = {"experiment":"JSON-OPTIONS-REUSE-01","status":status,"noAutoRetry":True,
               "nativeProcessesStarted":native_starts,"receipts":receipts}
    text = json.dumps(payload,ensure_ascii=False,indent=2)
    (STAGING/"command-receipts.json").write_text(text,encoding="utf-8")
    if (OUT/"result").is_dir():
        (OUT/"result"/"command-receipts.json").write_text(text,encoding="utf-8")
def kill_owned_tree(process):
    # Cancels only the descendant tree created by this runner.
    if process.poll() is None:
        subprocess.run(["taskkill","/PID",str(process.pid),"/T","/F"],
                       stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=False)
        try: process.wait(timeout=5)
        except subprocess.TimeoutExpired: process.kill()
steps = [
("prepare",[str(PYTHON),str(HOST/"prepare.py"),"--repo",str(REPO),"--out",str(OUT)],30),
("build-A",["dotnet","build",str(OUT/"A"/"Probe.csproj"),"-c","Release","--nologo"],120),
("build-B",["dotnet","build",str(OUT/"B"/"Probe.csproj"),"-c","Release","--nologo"],120),
("A",["dotnet",str(OUT/"A"/"bin"/"Release"/"net9.0"/"JsonOptionsA.dll"),str(OUT),"A"],60),
("B",["dotnet",str(OUT/"B"/"bin"/"Release"/"net9.0"/"JsonOptionsB.dll"),str(OUT),"B"],60),
("compare",[str(PYTHON),str(OUT/"compare.py"),"--root",str(OUT)],30),
]
for name,argv,timeout in steps:
    stdout,stderr = STAGING/(name+".stdout"),STAGING/(name+".stderr")
    start,started = utc(),time.perf_counter()
    status,exit_code,error,process = "RUNNING",None,None,None
    try:
        with stdout.open("xb") as so, stderr.open("xb") as se:
            process = subprocess.Popen(argv,cwd=REPO,stdout=so,stderr=se,
                                       creationflags=subprocess.CREATE_NEW_PROCESS_GROUP)
            if name in ("A","B"): native_starts += 1
            exit_code = process.wait(timeout=timeout)
            status = "COMPLETED" if exit_code == 0 else "FAILED"
    except subprocess.TimeoutExpired:
        status,error = "TIMEOUT",f"Timeout after {timeout}s"
        if process is not None: kill_owned_tree(process)
    except KeyboardInterrupt:
        # A user stop cancels our running child and immediately ends; no report/receipt work follows.
        if process is not None: kill_owned_tree(process)
        raise
    except Exception as exc:
        status,error = "FAILED_TO_START",str(exc)
    receipt = {"step":name,"argv":argv,"cwd":str(REPO),"startUtc":start,"finishUtc":utc(),
               "wallMs":(time.perf_counter()-started)*1000,"exit":exit_code,"status":status,
               "timeoutSeconds":timeout,"stdoutPath":str(stdout),"stderrPath":str(stderr),"error":error}
    receipts.append(receipt)
    if (OUT/"result").is_dir():
        for path in (stdout,stderr):
            if path.is_file(): shutil.copyfile(path,OUT/"result"/path.name)
    save_receipts(status)
    if status != "COMPLETED":
        print(json.dumps({"status":status,"failedStep":name,"nativeProcessesStarted":native_starts,
              "trainingStarted":False if name in ("prepare","build-A","build-B") else "See preserved native receipt; unknown if incomplete",
              "next":"Registry NEXT; no B after failed A; no retry"},ensure_ascii=False))
        raise SystemExit(1)
save_receipts("COMPLETED_ONE_BOUNDED_COMPARISON")
print("One comparison finished. Write one Russian report and candidate if beneficial, then registry NEXT.")



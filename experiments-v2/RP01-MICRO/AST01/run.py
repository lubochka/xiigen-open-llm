# -*- coding: utf-8 -*-
# AST-SIB-CACHE-01 phase controller: fixed phase -> argv/timeout table, no retries, no polling loops.
import argparse
import json
import os
import subprocess
import sys
import time

TIMEOUTS = {'build': 180, 'nA': 60, 'nB': 60, 'wB': 60, 'wA': 60, 'compare': 15}
ARMS = {'nA': ('A', 'narrow'), 'nB': ('B', 'narrow'), 'wA': ('A', 'wide'), 'wB': ('B', 'wide')}


def build_argv(phase, host, out):
    dll = os.path.join(host, 'bin', 'Release', 'net9.0', 'AstSibCache01.dll')
    if phase == 'build':
        return ['dotnet', 'build', os.path.join(host, 'Runner.csproj'), '-c', 'Release',
                '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false']
    if phase in ARMS:
        arm, profile = ARMS[phase]
        return ['dotnet', dll, '--arm', arm, '--profile', profile,
                '--output', os.path.join(out, phase)]
    if phase == 'compare':
        return ['dotnet', dll, '--compare', out]
    raise SystemExit(f'UNKNOWN_PHASE {phase}')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--host', required=True)
    parser.add_argument('--out', required=True)
    parser.add_argument('--phase', required=True)
    args = parser.parse_args()

    phase = args.phase
    timeout = TIMEOUTS[phase]
    argv = build_argv(phase, args.host, args.out)

    log_dir = os.path.join(args.out, phase) if phase in ARMS else os.path.join(args.out, '_phases')
    os.makedirs(log_dir, exist_ok=True)
    stdout_path = os.path.join(log_dir, 'stdout.txt' if phase in ARMS else f'{phase}-stdout.txt')
    stderr_path = os.path.join(log_dir, 'stderr.txt' if phase in ARMS else f'{phase}-stderr.txt')
    status_path = os.path.join(log_dir, f'process-status-{phase}.json')

    started = time.time()
    timed_out = False
    try:
        completed = subprocess.run(argv, capture_output=True, text=True, timeout=timeout)
        code, out_text, err_text = completed.returncode, completed.stdout, completed.stderr
    except subprocess.TimeoutExpired as expired:
        timed_out = True
        code = 124
        out_text = (expired.stdout or b'').decode('utf-8', 'replace') if isinstance(expired.stdout, bytes) else (expired.stdout or '')
        err_text = (expired.stderr or b'').decode('utf-8', 'replace') if isinstance(expired.stderr, bytes) else (expired.stderr or '')
        err_text += f'\nTIMEOUT after {timeout}s; only this process tree is terminated.\n'

    for path, text in ((stdout_path, out_text), (stderr_path, err_text)):
        if os.path.exists(path):
            path = path.replace('.txt', f'-{int(started)}.txt')
        with open(path, 'wb') as handle:
            handle.write(text.encode('utf-8'))

    with open(status_path, 'wb') as handle:
        handle.write(json.dumps({
            'phase': phase,
            'argv': argv,
            'timeout_s': timeout,
            'timed_out': timed_out,
            'exit_code': code,
            'elapsed_s': round(time.time() - started, 3),
            'automatic_retry': False,
        }, ensure_ascii=False, indent=2).encode('utf-8'))

    sys.stdout.write(out_text)
    sys.stderr.write(err_text)
    return code


if __name__ == '__main__':
    sys.exit(main())

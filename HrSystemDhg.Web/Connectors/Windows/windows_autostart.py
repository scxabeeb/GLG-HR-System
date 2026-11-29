#!/usr/bin/env python3
"""Per-user Windows login startup and retry supervisor. No administrator rights needed."""
import argparse
import glob
import os
from pathlib import Path
import subprocess
import sys
import time

VALUE = 'GaroweCityAttendance'
RUN_KEY = r'Software\Microsoft\Windows\CurrentVersion\Run'

def command(config):
    executable=Path(sys.executable)
    windowless=executable.with_name('pythonw.exe')
    return subprocess.list2cmdline([str(windowless if windowless.exists() else executable), str(Path(__file__).resolve()), '--run', '--config', str(Path(config).resolve())])

def install(config):
    if sys.platform!='win32':raise OSError('Automatic startup must be configured on the Windows attendance computer.')
    config=Path(config).resolve()
    if not config.is_file():raise ValueError('Choose an existing downloaded configuration.')
    import winreg
    with winreg.CreateKey(winreg.HKEY_CURRENT_USER,RUN_KEY) as key:
        winreg.SetValueEx(key,VALUE,0,winreg.REG_SZ,command(config))

def remove():
    import winreg
    with winreg.CreateKey(winreg.HKEY_CURRENT_USER,RUN_KEY) as key:
        try:winreg.DeleteValue(key,VALUE)
        except FileNotFoundError:pass

def supervise(config):
    import msvcrt
    folder=Path(__file__).resolve().parent
    # A persistent one-byte file lock prevents duplicate supervisors for this installation.
    with open(folder/'connector-startup.lock','a+b') as lock:
        lock.seek(0);lock.write(b'0');lock.flush();lock.seek(0)
        try:msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
        except OSError:return
        while True:
            log=folder/'connector-startup.log'
            if log.exists() and log.stat().st_size>1024*1024:
                log.replace(folder/'connector-startup.previous.log')
            # Network or Ethernet may not be ready at login. Receiver retries missing
            # addresses; this supervisor restarts the process after unexpected exits.
            with open(log,'ab',buffering=0) as output:
                subprocess.run([sys.executable,'-u',str(folder/'attendance_connector.py'),'--config',str(Path(config).resolve())],cwd=folder,stdin=subprocess.DEVNULL,stdout=output,stderr=output,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
            time.sleep(15)

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--config');parser.add_argument('--run',action='store_true');parser.add_argument('--remove',action='store_true');args=parser.parse_args()
    if sys.platform!='win32':parser.error('Run this tool on the Windows attendance computer.')
    if args.remove:remove();print('Automatic startup disabled. A currently running connector is unchanged.');return
    if not args.config:
        files=sorted(glob.glob(str(Path(__file__).resolve().parent/'attendance-connector-*.json')))
        if not files:parser.error('Put the downloaded device configuration in this extracted folder.')
        for i,path in enumerate(files,1):print(i,Path(path).name)
        try:args.config=files[int(input('Configuration number: '))-1] if len(files)>1 else files[0]
        except (ValueError,IndexError):parser.error('Choose a listed configuration.')
    if args.run:supervise(args.config)
    else:
        install(args.config)
        print('Enabled automatic attendance startup when this Windows user signs in. Keep this folder and configuration in place. Use Open Windows setup.cmd to start now.')
if __name__=='__main__':main()

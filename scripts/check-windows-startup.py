"""Windows startup contract tests; no real registry/network/process changes."""
import importlib.util
from pathlib import Path
import tempfile
import types
import unittest
from unittest.mock import patch,MagicMock
path=Path(__file__).resolve().parents[1]/'HrSystemDhg.Web/Connectors/Windows/windows_autostart.py'
spec=importlib.util.spec_from_file_location('startup',path);startup=importlib.util.module_from_spec(spec);spec.loader.exec_module(startup)
class StartupChecks(unittest.TestCase):
 def test_registers_current_user_only_and_keeps_config_path_quoted(self):
  registry=MagicMock();registry.HKEY_CURRENT_USER='current-user';registry.REG_SZ=1
  with tempfile.TemporaryDirectory(prefix='office config ') as folder:
   config=Path(folder)/'attendance-connector-1.json';config.write_text('{}')
   with patch.object(startup.sys,'platform','win32'),patch.dict('sys.modules',{'winreg':registry}):startup.install(config)
   registry.CreateKey.assert_called_once_with('current-user',startup.RUN_KEY)
   command=registry.SetValueEx.call_args.args[-1]
   self.assertIn('"'+str(config.resolve())+'"',command);self.assertIn('--run --config',command)
 def test_refuses_missing_configuration(self):
  with patch.object(startup.sys,'platform','win32'):
   with self.assertRaises(ValueError):startup.install('/missing/attendance.json')
 def test_restarts_failed_receiver_without_logging_secrets(self):
  with tempfile.TemporaryDirectory() as folder:
   fakepath=Path(folder)/'windows_autostart.py';fakepath.touch()
   config=Path(folder)/'attendance-connector-1.json';config.write_text('{"key":"private-test-key"}')
   with patch.object(startup,'__file__',str(fakepath)),patch.dict('sys.modules',{'msvcrt':types.SimpleNamespace(LK_NBLCK=1,locking=lambda *a:None)}),patch.object(startup.subprocess,'run') as run,patch.object(startup.time,'sleep',side_effect=[None,KeyboardInterrupt]):
    with self.assertRaises(KeyboardInterrupt):startup.supervise(config)
    self.assertEqual(run.call_count,2)
    self.assertNotIn('private-test-key',(Path(folder)/'connector-startup.log').read_text())
if __name__=='__main__':unittest.main()

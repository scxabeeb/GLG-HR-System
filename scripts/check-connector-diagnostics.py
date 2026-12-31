import importlib.util
from pathlib import Path
import socket
import ssl
import urllib.error
import unittest

spec=importlib.util.spec_from_file_location('connector',Path(__file__).resolve().parents[1]/'HrSystemDhg.Web/Connectors/attendance_connector.py')
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)

class Diagnostics(unittest.TestCase):
    def test_network_causes(self):
        for cause,expected in [(socket.gaierror('private-secret'),'DNS'),(TimeoutError('private-secret'),'timed out'),
                (ssl.SSLCertVerificationError('private-secret'),'certificate'),(ConnectionRefusedError('private-secret'),'refused')]:
            message=module.cloud_error(urllib.error.URLError(cause))
            self.assertIn(expected,message);self.assertNotIn('private-secret',message)
    def test_http_error_does_not_expose_url_or_key(self):
        message=module.cloud_error(urllib.error.HTTPError('https://secret.invalid/key',401,'private-secret',{},None))
        self.assertIn('pairing rejected',message);self.assertNotIn('secret.invalid',message);self.assertNotIn('private-secret',message)

if __name__=='__main__':unittest.main()

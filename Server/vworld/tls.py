"""The world's own TLS certificate and key, in one file so they can't come apart. Devices remember its fingerprint."""
import hashlib
import os
import re
import ssl
import subprocess
import tempfile

CERTIFICATE = re.compile(r"-----BEGIN CERTIFICATE-----.*?-----END CERTIFICATE-----", re.DOTALL)


def path(folder):
    return os.path.join(folder, "tls", "server.pem")


def _legacy(folder):
    return os.path.join(folder, "tls", "cert.pem"), os.path.join(folder, "tls", "key.pem")


def combine(cert, key):
    return cert.rstrip("\n") + "\n" + key.rstrip("\n") + "\n"


def _context():
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.minimum_version = ssl.TLSVersion.TLSv1_2
    # For TLS 1.2; the 1.3 suites are all sound and aren't set by this.
    context.set_ciphers("ECDHE+AESGCM:ECDHE+CHACHA20")
    context.options |= getattr(ssl, "OP_NO_RENEGOTIATION", 0)
    return context


def replace(folder, combined):
    """Swaps in a certificate and its key together, if they belong together."""
    from .store import write_atomically

    # Tried out first in a private file elsewhere, so a bad pair leaves no trace.
    with tempfile.NamedTemporaryFile("w", encoding="ascii") as draft:
        draft.write(combined)
        draft.flush()
        try:
            _context().load_cert_chain(draft.name)
        except ssl.SSLError:
            return False
    os.makedirs(os.path.dirname(path(folder)), mode=0o700, exist_ok=True)
    write_atomically(path(folder), combined)
    for old in _legacy(folder):
        if os.path.exists(old):
            os.remove(old)
    return True


def create(folder):
    """A new certificate and key, replacing any there are."""
    with tempfile.TemporaryDirectory() as scratch:
        cert, key = os.path.join(scratch, "cert.pem"), os.path.join(scratch, "key.pem")
        subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:3072", "-sha256", "-nodes", "-days", "3650",
                        "-subj", "/CN=opentown-world", "-keyout", key, "-out", cert], check=True, capture_output=True)
        with open(cert, encoding="ascii") as made, open(key, encoding="ascii") as secret:
            replace(folder, combine(made.read(), secret.read()))


def _adopt(folder):
    """Takes over the two files older servers kept. A crash between replacing them left the new
    certificate still beside the old one."""
    cert, key = _legacy(folder)
    for candidate in (cert, cert + ".new"):
        if os.path.exists(candidate) and os.path.exists(key):
            with open(candidate, encoding="ascii") as made, open(key, encoding="ascii") as secret:
                if replace(folder, combine(made.read(), secret.read())):
                    return


def load(folder):
    """(server context, fingerprint), making the certificate the first time."""
    if not os.path.exists(path(folder)):
        _adopt(folder)
    if not os.path.exists(path(folder)):
        create(folder)
    context = _context()
    context.load_cert_chain(path(folder))
    with open(path(folder), encoding="ascii") as file:
        certificate = CERTIFICATE.search(file.read())[0]
    return context, hashlib.sha256(ssl.PEM_cert_to_DER_cert(certificate)).hexdigest()


def expires(folder):
    """When the certificate runs out, as openssl words it."""
    try:
        said = subprocess.run(["openssl", "x509", "-enddate", "-noout", "-in", path(folder)], check=True, capture_output=True, text=True)
    except (OSError, subprocess.CalledProcessError):
        return ""
    return said.stdout.strip().partition("=")[2]

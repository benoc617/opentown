"""The world's own TLS certificate. Devices remember its fingerprint."""
import hashlib
import os
import ssl
import subprocess


def paths(folder):
    return os.path.join(folder, "tls", "cert.pem"), os.path.join(folder, "tls", "key.pem")


def create(folder):
    """A new certificate and key, replacing any there are."""
    cert, key = paths(folder)
    os.makedirs(os.path.dirname(cert), mode=0o700, exist_ok=True)
    subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:3072", "-sha256", "-nodes", "-days", "3650",
                    "-subj", "/CN=opentown-world", "-keyout", key + ".new", "-out", cert + ".new"], check=True, capture_output=True)
    for path in (key, cert):
        os.chmod(path + ".new", 0o600)
        os.replace(path + ".new", path)


def load(folder):
    """(server context, fingerprint), making the certificate the first time."""
    cert, key = paths(folder)
    if not os.path.exists(cert) or not os.path.exists(key):
        create(folder)
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.minimum_version = ssl.TLSVersion.TLSv1_2
    # For TLS 1.2; the 1.3 suites are all sound and aren't set by this.
    context.set_ciphers("ECDHE+AESGCM:ECDHE+CHACHA20")
    context.options |= getattr(ssl, "OP_NO_RENEGOTIATION", 0)
    context.load_cert_chain(cert, key)
    with open(cert, encoding="ascii") as file:
        return context, hashlib.sha256(ssl.PEM_cert_to_DER_cert(file.read())).hexdigest()


def expires(folder):
    """When the certificate runs out, as openssl words it."""
    try:
        said = subprocess.run(["openssl", "x509", "-enddate", "-noout", "-in", paths(folder)[0]], check=True, capture_output=True, text=True)
    except (OSError, subprocess.CalledProcessError):
        return ""
    return said.stdout.strip().partition("=")[2]

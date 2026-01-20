import time
import uuid
import json
import base64
import requests
import jwt
from cryptography.hazmat.primitives import serialization
from cryptography.hazmat.primitives.asymmetric import rsa
from cryptography.hazmat.backends import default_backend

# =========================
# CONFIG
# =========================

CLIENT_ID = "Pe4BnftcsxTHaGRF449vAd3ucqAUP4KtdRhvndd1cDk"
TOKEN_ENDPOINT = "https://staging-oauthserver.ecwcloud.com/oauth/oauth2/token"
FHIR_BASE_URL = "https://staging-fhir.ecwcloud.com/fhir/r4/FFBJCD"
SCOPE = "system/Group.read system/PractitionerRole.read system/Device.read system/Practitioner.read system/Encounter.read system/AllergyIntolerance.read system/DiagnosticReport.read system/MedicationRequest.read system/Provenance.read system/Location.read system/RelatedPerson.read system/Immunization.read system/Goal.read system/Patient.read system/MedicationAdministration.read system/Condition.read system/Organization.read system/Observation.read system/CarePlan.read system/Binary.read system/CareTeam.read system/DocumentReference.read system/Procedure.read system/Medication.read"
PRIVATE_JWK_FILE = "Jwk.private.json"
ALGORITHM = "RS384"
TOKEN_LIFETIME = 300  # 5 minutes

# =========================
# LOAD PRIVATE JWK
# =========================

def jwk_to_rsa_private_key(jwk_dict):
    """
    Convert JWK to RSA private key object using cryptography library
    """
    def decode_base64url(value):
        padding = 4 - len(value) % 4
        if padding != 4:
            value += '=' * padding
        return base64.urlsafe_b64decode(value)
    
    n = int.from_bytes(decode_base64url(jwk_dict['n']), 'big')
    e = int.from_bytes(decode_base64url(jwk_dict['e']), 'big')
    d = int.from_bytes(decode_base64url(jwk_dict['d']), 'big')
    p = int.from_bytes(decode_base64url(jwk_dict['p']), 'big')
    q = int.from_bytes(decode_base64url(jwk_dict['q']), 'big')
    
    dp = int.from_bytes(decode_base64url(jwk_dict['dp']), 'big') if 'dp' in jwk_dict else None
    dq = int.from_bytes(decode_base64url(jwk_dict['dq']), 'big') if 'dq' in jwk_dict else None
    qi = int.from_bytes(decode_base64url(jwk_dict['qi']), 'big') if 'qi' in jwk_dict else None
    
    private_numbers = rsa.RSAPrivateNumbers(
        p=p,
        q=q,
        d=d,
        dmp1=dp,
        dmq1=dq,
        iqmp=qi,
        public_numbers=rsa.RSAPublicNumbers(e=e, n=n)
    )
    
    return private_numbers.private_key(default_backend())

with open(PRIVATE_JWK_FILE, "r") as f:
    private_jwk = json.load(f)

# Verify it can sign
if "sign" not in private_jwk.get("key_ops", []):
    raise ValueError("Private JWK must have 'sign' in key_ops")

KID = private_jwk.get("kid")
private_key = jwk_to_rsa_private_key(private_jwk)

# =========================
# CREATE CLIENT ASSERTION
# =========================

def create_client_assertion():
    now = int(time.time())

    payload = {
        "iss": CLIENT_ID,
        "sub": CLIENT_ID,
        "aud": TOKEN_ENDPOINT,
        "exp": now + TOKEN_LIFETIME,
        "jti": str(uuid.uuid4())
    }

    token = jwt.encode(
        payload,
        private_key,
        algorithm=ALGORITHM,
        headers={
            "kid": KID,
            "typ": "JWT"
        }
    )

    print("Client assertion header:", jwt.get_unverified_header(token))
    decoded_payload = jwt.decode(token, options={"verify_signature": False})
    print("Client assertion payload:", decoded_payload)
    print("Client assertion:", token)
    return token

# =========================
# GET ACCESS TOKEN
# =========================

def get_access_token():
    client_assertion = create_client_assertion()

    data = {
        "grant_type": "client_credentials",
        "client_id": CLIENT_ID,
        "scope": SCOPE,
        "client_assertion_type": "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
        "client_assertion": client_assertion,
    }

    headers = {"Content-Type": "application/x-www-form-urlencoded"}

    response = requests.post(
        TOKEN_ENDPOINT,
        data=data,
        headers=headers,
        timeout=30
    )

    print("Token HTTP Status:", response.status_code)
    print("Token Response:", response.text)
    response.raise_for_status()
    return response.json()

# =========================
# CALL FHIR PATIENT SEARCH
# =========================

def search_patient_by_name(access_token, name):
    url = f"{FHIR_BASE_URL}/Patient"
    headers = {
        "Authorization": f"Bearer {access_token}",
        "Accept": "application/fhir+json"
    }
    params = {"name": name}

    response = requests.get(url, headers=headers, params=params, timeout=30)
    print("FHIR HTTP Status:", response.status_code)
    print("FHIR Response:", response.text)
    response.raise_for_status()
    return response.json()

# =========================
# MAIN
# =========================

if __name__ == "__main__":
    token_response = get_access_token()
    access_token = token_response["access_token"]

    print("\n✅ ACCESS TOKEN RECEIVED\n")

    patient_response = search_patient_by_name(
        access_token=access_token,
        name="john"
    )

    print("\n✅ PATIENT SEARCH RESULT\n")
    print(json.dumps(patient_response, indent=2))

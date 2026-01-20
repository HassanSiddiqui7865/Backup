import time
import uuid
import json
import secrets
import hashlib
import base64
import requests
from urllib.parse import urlencode
from fastapi import FastAPI, Request
from fastapi.responses import HTMLResponse, JSONResponse
import uvicorn

# =========================
# CONFIG
# =========================

CLIENT_ID = "Pe4BnftcsxTHaGRF449vAd3ucqAUP4KtdRhvndd1cDk"
AUTH_URL = "https://staging-oauthserver.ecwcloud.com/oauth/oauth2/authorize"
TOKEN_URL = "https://staging-oauthserver.ecwcloud.com/oauth/oauth2/token"
REDIRECT_URI = "https://391c2f57da1c.ngrok-free.app/callback"
FHIR_BASE = "https://staging-fhir.ecwcloud.com/fhir/r4/FFBJCD"

# =========================
# FASTAPI APP
# =========================

app = FastAPI()

# Store state and code_verifier for verification
oauth_state_store = {}

# =========================
# OAUTH HELPER FUNCTIONS
# =========================

def generate_state():
    return secrets.token_urlsafe(32)

def generate_pkce():
    code_verifier = secrets.token_urlsafe(32)
    code_challenge = base64.urlsafe_b64encode(
        hashlib.sha256(code_verifier.encode()).digest()
    ).decode().rstrip('=')
    return code_verifier, code_challenge

def get_auth_url(state, launch_context=None, use_pkce=False):
    code_verifier = None
    code_challenge = None
    
    if use_pkce:
        code_verifier, code_challenge = generate_pkce()
        oauth_state_store[state] = {"code_verifier": code_verifier}
    
    params = {
        "response_type": "code",
        "client_id": CLIENT_ID,
        "redirect_uri": REDIRECT_URI,
        "scope": "launch patient/Observation.rs patient/Patient.rs openid fhirUser",
        "state": state,
        "aud": FHIR_BASE,
    }
    
    if launch_context:
        params["launch"] = launch_context
    
    if use_pkce and code_challenge:
        params["code_challenge_method"] = "S256"
        params["code_challenge"] = code_challenge
    
    return f"{AUTH_URL}?{urlencode(params)}", code_verifier

# =========================
# CALLBACK ENDPOINT
# =========================

@app.get("/callback")
async def callback(request: Request):
    query_params = dict(request.query_params)
    
    html_content = f"""
    <!DOCTYPE html>
    <html>
    <head>
        <title>OAuth Callback</title>
        <style>
            body {{
                font-family: Arial, sans-serif;
                max-width: 800px;
                margin: 50px auto;
                padding: 20px;
                background-color: #f5f5f5;
            }}
            .container {{
                background: white;
                padding: 30px;
                border-radius: 8px;
                box-shadow: 0 2px 4px rgba(0,0,0,0.1);
            }}
            h1 {{
                color: #333;
            }}
            .param {{
                margin: 10px 0;
                padding: 10px;
                background: #f9f9f9;
                border-left: 3px solid #4CAF50;
            }}
            .param strong {{
                color: #666;
            }}
            pre {{
                background: #f4f4f4;
                padding: 15px;
                border-radius: 4px;
                overflow-x: auto;
            }}
            .error {{
                border-left-color: #f44336;
            }}
        </style>
    </head>
    <body>
        <div class="container">
            <h1>OAuth Callback Received</h1>
            <p>Callback parameters:</p>
            <div class="param">
                <strong>All Parameters:</strong>
                <pre>{json.dumps(query_params, indent=2)}</pre>
            </div>
    """
    
    if "code" in query_params:
        html_content += f"""
            <div class="param">
                <strong>Authorization Code:</strong> {query_params['code']}
            </div>
        """
    
    if "state" in query_params:
        state = query_params['state']
        html_content += f"""
            <div class="param">
                <strong>State:</strong> {state}
            </div>
        """
        if state in oauth_state_store:
            html_content += f"""
            <div class="param">
                <strong>State Verified:</strong> Valid
            </div>
        """
        else:
            html_content += f"""
            <div class="param error">
                <strong>State Warning:</strong> State not found in store
            </div>
        """
    
    if "error" in query_params:
        html_content += f"""
            <div class="param error">
                <strong>Error:</strong> {query_params.get('error')}
                <br><strong>Error Description:</strong> {query_params.get('error_description', 'N/A')}
            </div>
        """
    
    html_content += """
        </div>
    </body>
    </html>
    """
    
    return HTMLResponse(content=html_content)

@app.get("/callback/json")
async def callback_json(request: Request):
    query_params = dict(request.query_params)
    state = query_params.get("state")
    
    result = {
        "parameters": query_params,
        "state_verified": state in oauth_state_store if state else False
    }
    
    return JSONResponse(content=result)

# =========================
# OAUTH ENDPOINTS
# =========================

@app.get("/")
async def root():
    return {
        "message": "OAuth Callback Server",
        "endpoints": {
            "/": "This page",
            "/authorize": "Generate authorization URL",
            "/callback": "OAuth callback endpoint",
            "/callback/json": "OAuth callback endpoint (JSON)"
        }
    }

@app.get("/authorize")
async def authorize(launch: str = None, use_pkce: bool = False):
    state = generate_state()
    auth_url, code_verifier = get_auth_url(state, launch_context=launch, use_pkce=use_pkce)
    
    result = {
        "state": state,
        "authorization_url": auth_url,
        "redirect_uri": REDIRECT_URI
    }
    
    if code_verifier:
        result["code_verifier"] = code_verifier
        result["note"] = "Save code_verifier for token exchange"
    
    return JSONResponse(content=result)

# =========================
# MAIN
# =========================

if __name__ == "__main__":
    print("=" * 80)
    print("OAUTH CALLBACK SERVER")
    print("=" * 80)
    print(f"Callback URL: {REDIRECT_URI}")
    print(f"Server starting on http://localhost:8000")
    print(f"\nEndpoints:")
    print(f"  GET / - Server info")
    print(f"  GET /authorize?launch=<launch_context>&use_pkce=true - Generate auth URL")
    print(f"  GET /callback - OAuth callback (HTML)")
    print(f"  GET /callback/json - OAuth callback (JSON)")
    print("=" * 80)
    
    uvicorn.run(app, host="0.0.0.0", port=8000)

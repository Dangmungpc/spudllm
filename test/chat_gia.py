"""May chu gia de thu khung chat (khong can model). python chat_gia.py -> http://127.0.0.1:17900/"""
import json,time,os
from http.server import ThreadingHTTPServer,BaseHTTPRequestHandler
UI=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'ui','index.html')
MAU='''## Kết quả
Dòng **đậm**, *nghiêng*, `mã <b>x</b>`. <img src=x onerror="window.HACK=1"> <script>window.HACK=1</script>

1. Một
2. Hai

- a
- b

| Món | Giá |
|---|---|
| RAM | <i>x</i> |

```html
<script>window.HACK=1</script>
**giữ nguyên**
```
Xong 2 * 3 * 4.'''
class H(BaseHTTPRequestHandler):
    def log_message(s,*a): pass
    def ra(s,ma,kieu,b):
        s.send_response(ma); s.send_header('Content-Type',kieu); s.send_header('Content-Length',str(len(b))); s.end_headers(); s.wfile.write(b)
    def do_GET(s):
        if s.path=='/props': return s.ra(200,'application/json',b'{"default_generation_settings":{"n_ctx":4096}}')
        s.ra(200,'text/html; charset=utf-8',open(UI,'rb').read())
    def do_POST(s):
        d=json.loads(s.rfile.read(int(s.headers['Content-Length']))); H.cuoi=d; q=d['messages'][-1]['content']
        if 'LOI400' in q: return s.ra(400,'application/json',json.dumps({'error':{'message':'cau hoi dai qua'}}).encode())
        s.send_response(200); s.send_header('Content-Type','text/event-stream'); s.end_headers()
        kq=MAU if 'MAU' in q else 'n=%d ky_tu=%d '%(len(d['messages']),sum(len(m['content']) for m in d['messages']))+'chữ '*(200 if 'DAI' in q else 3)
        for i in range(0,len(kq),7):
            b=('data: '+json.dumps({'choices':[{'delta':{'content':kq[i:i+7]}}]},ensure_ascii=False)+'\n\n').encode()
            s.wfile.write(b[:len(b)//2]); s.wfile.flush(); s.wfile.write(b[len(b)//2:]); s.wfile.flush(); time.sleep(.01)
            if 'DUT' in q and i>30: return
        s.wfile.write(b'data: {"choices":[{"delta":{},"finish_reason":"stop"}],"timings":{"predicted_per_second":7.9,"prompt_ms":1200}}\n\ndata: [DONE]\n\n')
ThreadingHTTPServer(('127.0.0.1',17900),H).serve_forever()
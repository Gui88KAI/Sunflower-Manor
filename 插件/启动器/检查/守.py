# 只看不碰：守着这么多秒，画那一层什么时候藏了、什么时候被压到 Claude 下面，那时窗口是什么状态。python -X utf8 插件/启动器/检查/守.py 80
import ctypes,ctypes.wintypes as w,time,sys
u=ctypes.windll.user32; u.SetProcessDPIAware(); u.GetWindow.restype=ctypes.c_void_p; u.FindWindowW.restype=ctypes.c_void_p; u.GetForegroundWindow.restype=ctypes.c_void_p
V=ctypes.c_void_p
def main():
    best=[None]
    E=ctypes.WINFUNCTYPE(ctypes.c_bool,V,V)
    def cb(h,l):
        c=ctypes.create_unicode_buffer(64); u.GetClassNameW(V(h),c,64); b=ctypes.create_unicode_buffer(200); u.GetWindowTextW(V(h),b,200)
        if c.value=='Chrome_WidgetWin_1' and b.value.endswith('Claude'): best[0]=h; return False
        return True
    u.EnumWindows(E(cb),None); return best[0]
app=main(); pane=u.FindWindowW(None,'Claude 半边脸'); pet=u.FindWindowW(None,'Claude 桌宠'); t0=time.perf_counter(); was=None; n=0; since=0
def above():
    h=u.GetWindow(V(app),3); i=0
    while h and i<300:
        if h==pane: return True
        h=u.GetWindow(V(h),3); i+=1
    return False
print('窗口',app,'画',pane); rows=[]
while time.perf_counter()-t0<float(sys.argv[1]):
    s=(bool(u.IsWindowVisible(V(pane))),bool(u.IsIconic(V(app))),above(),(u.GetForegroundWindow() or 0)==app)
    if s!=was:
        now=time.perf_counter()-t0
        if was is not None: rows.append((since,(now-since)*1000,was))
        was=s; since=now
    n+=1; time.sleep(.002)
rows.append((since,(time.perf_counter()-t0-since)*1000,was))
for a,d,s in rows: print('%.2f 秒起 %d 毫秒：画%s，窗口%s，画在%s，最前面%s'%(a,d,'看得见' if s[0] else '藏着','最小化了' if s[1] else '开着','上面' if s[2] else '下面','是 Claude' if s[3] else '是别的'))
print('看了',n,'眼')

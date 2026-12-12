"""Cliente del puente Unity MCP YA instalado/activo. No inicia Unity.

Protocolo leido del paquete com.unity.ai.assistant del proyecto. Descubre el
nombre/esquema de herramienta en el handshake; no modifica permisos/settings.
Aborta si hay denegacion o aprobacion pendiente. Usar solo scripts de prueba
aislados que no guarden ni alteren la escena abierta.
"""
import argparse
import ctypes
import json
import msvcrt
import os
from pathlib import Path
import time


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--code',type=Path,required=True)
    ap.add_argument('--out',type=Path,required=True)
    ap.add_argument('--timeout',type=int,default=120)
    args=ap.parse_args()
    editor=json.loads(Path('Library/EditorInstance.json').read_text())
    suffix='-'+str(editor['process_id'])
    names=[n for n in os.listdir('\\\\.\\pipe\\') if n.startswith('unity-mcp-') and n.endswith(suffix)]
    if len(names)!=1:raise RuntimeError('No hay un puente unico ya activo para el Editor de este proyecto.')
    transcript=[];buffer=b'';end=time.monotonic()+args.timeout
    try:
        with open('\\\\.\\pipe\\'+names[0],'r+b',buffering=0) as pipe:
            handle=msvcrt.get_osfhandle(pipe.fileno())
            def read():
                nonlocal buffer
                while time.monotonic()<end:
                    if b'\n' in buffer:
                        line,buffer=buffer.split(b'\n',1);message=json.loads(line);transcript.append(message)
                        if message.get('type') in ('approval_pending','approval_denied'):
                            raise PermissionError('Unity exige aprobacion o denego la conexion: '+str(message))
                        return message
                    count=ctypes.c_ulong()
                    if not ctypes.windll.kernel32.PeekNamedPipe(ctypes.c_void_p(handle),None,0,None,ctypes.byref(count),None):
                        raise ConnectionError('Puente desconectado (posible recarga de dominio); sin reintento automatico de comandos.')
                    if count.value:buffer+=pipe.read(count.value)
                    else:time.sleep(.02)
                raise TimeoutError('Sin respuesta dentro del plazo. No se afirma que el comando haya terminado.')
            def send(kind,params):
                pipe.write((json.dumps({'type':kind,'params':params})+'\n').encode('utf-8'))
            handshake=read()
            if handshake.get('type')!='handshake':raise RuntimeError(handshake)
            tool=next(t for t in handshake['tools'] if t.get('title')=='Compile and execute a C# script')
            assert 'Code' in tool['inputSchema']['properties']
            send('set_client_info',{'name':'opencode-ficct-native-tests','version':'1','title':'FICCT — diagnostico nativo aislado'})
            while True:
                info=read()
                if info.get('status') in ('success','error'):
                    if info['status']!='success':raise RuntimeError(info)
                    break
            send(tool['name'],{'Code':args.code.read_text(encoding='utf-8-sig'),'Title':'FICCT: prueba nativa aislada, sin guardar escenas'})
            while True:
                result=read()
                if result.get('status') in ('success','error'):
                    print(json.dumps(result,ensure_ascii=False,indent=2))
                    if result.get('status')!='success' or result.get('result',{}).get('success') is False:
                        raise RuntimeError('Unity rechazo o no completo el comando. Consulte el transcript; no se declara exito.')
                    break
    finally:
        args.out.parent.mkdir(parents=True,exist_ok=True)
        args.out.write_text(json.dumps(transcript,ensure_ascii=False,indent=2),encoding='utf-8')


if __name__=='__main__':main()

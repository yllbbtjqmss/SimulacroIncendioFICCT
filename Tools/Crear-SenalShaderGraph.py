"""Genera un Shader Graph URP real con nodos estandar de la version instalada.
No modifica paquetes ni escribe un shader manual. Solo crea el recurso propio.
"""
import copy
import json
from pathlib import Path
import uuid

ROOT=Path(__file__).resolve().parents[1]
SG=next((ROOT/'Library/PackageCache').glob('com.unity.shadergraph@*'))


def objects(path):
    text=path.read_text(encoding='utf-8-sig');dec=json.JSONDecoder();pos=0;out=[]
    while pos<len(text):
        while pos<len(text) and text[pos].isspace():pos+=1
        if pos==len(text):break
        obj,end=dec.raw_decode(text,pos);out.append(obj);pos=end
    return out


def main():
    template=objects(SG/'GraphTemplates/Cross Pipeline/Unlit Simple.shadergraph')
    catalog={}
    for path in list((SG/'GraphTemplates').rglob('*.shadergraph'))+list((SG/'Samples~').rglob('*.shadergraph')):
        try:obs=objects(path)
        except (ValueError,UnicodeError):continue
        index={o.get('m_ObjectId'):o for o in obs}
        for obj in obs:
            typ=obj.get('m_Type','').split('.')[-1]
            if typ not in catalog:catalog[typ]=(obj,index)
        if all(k in catalog for k in ('LerpNode','SaturateNode','SubtractNode','MultiplyNode','SineNode','AddNode','TimeNode','PropertyNode','Vector1ShaderProperty','ColorShaderProperty')):break
    uid=lambda name:uuid.uuid5(uuid.NAMESPACE_URL,'ficct/senal/'+name).hex
    graph=copy.deepcopy(template[0]);index={o.get('m_ObjectId'):o for o in template};out=[];nodes=[];props=[];edges=[]
    graph['m_ObjectId']=uid('Graph');graph['m_Path']='FICCT/Simulacro';graph['m_CategoryData']=[]
    keep=[]
    for obj in template:
        typ=obj.get('m_Type','')
        if 'UniversalTarget' in typ or 'UniversalUnlitSubTarget' in typ:keep.append(copy.deepcopy(obj))
    target=next(o for o in keep if o['m_Type'].endswith('UniversalTarget'));graph['m_ActiveTargets']=[{'m_Id':target['m_ObjectId']}]
    for context in ('m_VertexContext','m_FragmentContext'):
        selected=[]
        for entry in graph[context]['m_Blocks']:
            obj=index[entry['m_Id']]
            if context=='m_FragmentContext' and obj.get('m_SerializedDescriptor') not in ('SurfaceDescription.BaseColor','SurfaceDescription.Alpha'):continue
            selected.append(entry);nodes.append(entry)
            out.append(copy.deepcopy(obj))
            for slot in obj['m_Slots']:out.append(copy.deepcopy(index[slot['m_Id']]))
        graph[context]['m_Blocks']=selected
    def clone(typ,name):
        original,idx=catalog[typ];obj=copy.deepcopy(original);obj['m_ObjectId']=uid(name);obj['m_Group']={'m_Id':''}
        obj['m_DrawState']={'m_Expanded':True,'m_Position':{'serializedVersion':'2','x':-1200+len(nodes)*130,'y':-150+(len(nodes)%5)*170,'width':180,'height':130}}
        newslots=[]
        for j,entry in enumerate(obj.get('m_Slots',[])):
            slot=copy.deepcopy(idx[entry['m_Id']]);slot['m_ObjectId']=uid(name+'/slot/'+str(j));newslots.append({'m_Id':slot['m_ObjectId']});out.append(slot)
        if 'm_Slots' in obj:obj['m_Slots']=newslots
        out.append(obj);nodes.append({'m_Id':obj['m_ObjectId']});return obj
    def prop(name,typ,value):
        obj=copy.deepcopy(catalog[typ][0]);obj['m_ObjectId']=uid('prop'+name);obj['m_Guid']={'m_GuidSerialized':str(uuid.UUID(hex=uid(name+'guid')))}
        obj['m_Name']=name;obj['m_DefaultReferenceName']=name;obj['m_OverrideReferenceName']=name;obj['m_GeneratePropertyBlock']=True;obj['m_Value']=value
        props.append({'m_Id':obj['m_ObjectId']});out.append(obj)
        node=clone('PropertyNode',name);node['m_Property']={'m_Id':obj['m_ObjectId']}
        return node['m_ObjectId'],0
    def edge(a,b,port):
        edges.append({'m_OutputSlot':{'m_Node':{'m_Id':a[0]},'m_SlotId':a[1]},'m_InputSlot':{'m_Node':{'m_Id':b['m_ObjectId']},'m_SlotId':port}})
    def mathnode(typ,name,inputs,output):
        n=clone(typ,name)
        for port,source in inputs.items():
            if isinstance(source,tuple):edge(source,n,port)
            else:
                for slotref in n['m_Slots']:
                    slot=next(o for o in out if o.get('m_ObjectId')==slotref['m_Id'])
                    if slot['m_Id']==port:
                        val=slot.get('m_Value',0)
                        slot['m_Value']={k:source for k in val} if isinstance(val,dict) else source
        return n['m_ObjectId'],output
    normal=prop('_ColorNormal','ColorShaderProperty',{'r':0.02,'g':0.25,'b':0.08,'a':1})
    emergencia=prop('_ColorEmergencia','ColorShaderProperty',{'r':0.05,'g':1,'b':0.25,'a':1})
    bloqueado=prop('_ColorBloqueado','ColorShaderProperty',{'r':1,'g':0.025,'b':0.015,'a':1})
    intensidad=prop('_IntensidadEmisiva','Vector1ShaderProperty',3)
    estado=prop('_Estado','Vector1ShaderProperty',0)
    velocidad=prop('_VelocidadParpadeo','Vector1ShaderProperty',3)
    emergenciaT=mathnode('SaturateNode','Estado emergencia',{0:estado},1)
    resta=mathnode('SubtractNode','Estado menos uno',{0:estado,1:1},2)
    bloqueadoT=mathnode('SaturateNode','Estado bloqueado',{0:resta},1)
    color1=mathnode('LerpNode','Normal a emergencia',{0:normal,1:emergencia,2:emergenciaT},3)
    color2=mathnode('LerpNode','Disponible o bloqueada',{0:color1,1:bloqueado,2:bloqueadoT},3)
    tiempo=clone('TimeNode','Tiempo');t=(tiempo['m_ObjectId'],0)
    t=mathnode('MultiplyNode','Frecuencia',{0:t,1:velocidad},2)
    t=mathnode('SineNode','Parpadeo seno',{0:t},1)
    t=mathnode('MultiplyNode','Amplitud suave',{0:t,1:.2},2)
    t=mathnode('AddNode','Luz base',{0:t,1:.8},2)
    t=mathnode('LerpNode','Sin parpadeo normal',{0:1,1:t,2:emergenciaT},3)
    fuerza=mathnode('LerpNode','Emision segun estado',{0:.25,1:intensidad,2:emergenciaT},3)
    color=mathnode('MultiplyNode','Color emisivo',{0:color2,1:fuerza},2)
    color=mathnode('MultiplyNode','Salida modulada',{0:color,1:t},2)
    base=next(o for o in out if o.get('m_SerializedDescriptor')=='SurfaceDescription.BaseColor');edge(color,base,0)
    graph['m_Nodes']=nodes;graph['m_Properties']=props;graph['m_Edges']=edges
    path=ROOT/'Assets/FICCTJugabilidad/SenalEvacuacion.shadergraph';path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text('\n\n'.join(json.dumps(o,indent=4) for o in [graph]+out+keep)+'\n',encoding='utf-8')
    print('Shader Graph REAL generado:',path,'nodos',len(nodes),'conexiones',len(edges))


if __name__=='__main__':main()

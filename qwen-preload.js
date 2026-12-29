const {contextBridge,ipcRenderer}=require('electron')
contextBridge.exposeInMainWorld('localChat',{
 send:(id,messages)=>ipcRenderer.send('qwen-send',id,messages),
 stop:()=>ipcRenderer.send('qwen-stop'),
 listen:fn=>ipcRenderer.on('qwen-event',(_,id,type,value)=>fn(id,type,value))
})

'use strict';
// Οι λεζάντες είναι ψημένες στο video: ο player προσθέτει μόνο «Παράλειψη» και ήχο.
const video=document.getElementById('intro'),button=document.getElementById('skip'),sound=document.getElementById('sound');
function updateSound(){const label=video.muted?'Ενεργοποίηση ήχου':'Σίγαση';sound.textContent=video.muted?'🔇':'🔊';sound.title=label;sound.setAttribute('aria-label',label);sound.setAttribute('aria-pressed',String(video.muted));}
video.volume=.72;updateSound();sound.addEventListener('click',()=>{video.muted=!video.muted;updateSound();});
let finished=false;
function done(reason){if(finished)return;finished=true;video.pause();window.chrome?.webview?.postMessage(reason);}
button.addEventListener('click',()=>done('skip'));document.addEventListener('keydown',e=>{if(e.key==='Escape')done('skip');});video.addEventListener('ended',()=>done('ended'));video.addEventListener('error',()=>done('error'));
if(matchMedia('(prefers-reduced-motion: reduce)').matches){video.muted=true;sound.hidden=true;video.pause();document.getElementById('stage').classList.add('still');setTimeout(()=>done('ended'),3000);}else{video.play().catch(()=>{if(finished)return;video.muted=true;updateSound();video.play().catch(()=>done('error'));});}

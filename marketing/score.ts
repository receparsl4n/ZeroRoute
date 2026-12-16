// Original score "Switchback" for ZeroRoute. 120 BPM, 48 kHz, no samples.
import {mkdirSync,writeFileSync} from 'node:fs';
const {sin,cos,exp,PI,pow,max,min,tanh,floor}=Math;
const rate=48000, tau=PI*2;
const hz=(m:number)=>440*pow(2,(m-69)/12);
let seed=5471;
function noise(){seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/2147483648-1}
const clip=(p:number)=>min(1,max(0,p));
const curve=(p:number)=>clip(p)**2*(3-2*clip(p));

function make(sting:boolean){
  const N=rate*(sting?6:40),L=new Float32Array(N),R=new Float32Array(N),send=new Float32Array(N);
  function play(start:number,length:number,level:number,pan:number,fx:number,sample:(x:number)=>number){
    const base=Math.round(rate*start),count=Math.round(length*rate);
    const a=cos((pan+1)*PI*.25),b=sin((pan+1)*PI*.25);
    for(let j=0;j<count && base+j<N;++j){
      const i=j+base;
      const v=sample(j/rate)*level*min(1,j/35,(count-1-j)/240);
      if(i>=0){L[i]+=v*a; R[i]+=v*b;send[i]+=v*fx;}
    }
  }
  function note(t:number,m:number,v:number,pan=0,len=1.9){
    const w=tau*hz(m);
    play(t,len,v,pan,.56,x=>{
      const p=x*w;
      const mod=(1.04*exp(-x*34)+.105)*sin(2.002*p);
      const a=1-exp(-300*x);
      return a*exp(-5.2*x/len)*(.68*sin(p+mod)+.32*sin(p*1.003+.13)+
        exp(-9*x)*(.17*sin(p*3.009)+.11*sin(4.003*p)))+.045*exp(-x*94)*noise()
    });
  }
  function pad(t:number,m:number,v:number,d:number,pan:number){
    const w=tau*hz(m);
    play(t,d,v,pan,.4,x=>{
      const p=x*w, e=curve(x/.43)*curve((d-x)/.92);
      const pump=1-.24*exp(-11*((x+t+.003)%.5));
      return e*pump*(.46*sin(p+.18*sin(PI*x))+.32*sin(.9969*p+1.4)+.22*sin(1.0047*p)+
        .12*sin(2.0003*p+sin(x*1.72))+.06*sin(3*p));
    });
  }
  function bass(t:number,m:number,v:number,d:number){
    const w=tau*hz(m);
    play(t,d,v,0,0,x=>{
      const p=x*w+.22*(1-exp(-34*x));
      return curve(x/.035)*curve((d-x)/.09)*exp(-1.53*x/d)*
       tanh(1.32*(sin(p)+.28*sin(2*p)+.11*sin(p*3+.1)+.06*sin(4*p)));
    });
  }
  function kick(t:number,v:number){
    play(t,.54,v,0,.017,x=>tanh((sin(tau*(49*x+2.85*(1-exp(-51*x))+.25*(1-exp(-370*x))))*1.6+.22*noise()*exp(-800*x))*exp(-10.7*x)));
  }
  function tap(t:number,v:number,p:number,open=false){
    let low=0,last=0;
    play(t,open?.245:.073,v,p,.22,x=>{
      const n=noise(),hi=n-last;last=n;low+=.59*(hi-low);
      return (hi-low+.22*sin(40312*x)*sin(16922*x))*exp(-(open?21:84)*x);
    });
  }
  function clap(t:number,v:number){
    let mid=0,low=0;
    play(t,.245,v,-.07,.27,x=>{
      const w=noise();mid+=.58*(w-mid);low+=.16*(mid-low);
      return (mid-low)*(exp(-21*x)+1.65*exp(-188*(x%.011))*exp(-52*x))+.28*exp(-43*x)*sin(tau*(187*x+.12*(1-exp(-77*x))));
    });
  }
  function breathe(t:number,v:number,d=.62){
    for(const pan of [-.77,.77]){
      let filt=0,low=0;
      play(t-d*.74,d,v*.67,pan,.29,x=>{
        const k=x/d,g=exp(-((k-.714)**2)*17);
        filt+=(.009+.18*g)*(noise()-filt);low+=.012*(filt-low);
        return (filt-low)*curve(k/.3)*g*curve((1-k)/.28)+.11*sin(tau*(107*x+103*x*k))*g*curve((1-k)/.31);
      });
    }
  }
  function drop(t:number,m:number){
    const f=hz(m);
    play(t,1.66,.48,0,.09,x=>sin(tau*(f*x+2.23*(1-exp(-18*x))))*exp(-3.23*x));
  }
  function signature(t:number){
    note(t,71,.25,-.26,2.6);note(t+.185,78,.19,.32,2.15);
    note(t+.49,76,.235,.06,2.9);note(t+.49,64,.13,-.28,2.9);
  }
  if(sting){
    [52,59,62,66,71].forEach((n,i)=>pad(.18+i*.042,n,.106,5.32,i*.38-.8));
    breathe(1.28,.25,1.24); drop(1.38,28); signature(1.39);
    breathe(2.52,.12);bass(2.46,35,.29,1.47);note(2.53,83,.115,-.3,2.3);
    note(3.38,78,.11,.35,1.9);note(3.76,76,.115,0,1.98);
  } else {
    // Each two-second bar includes a bass root and four upper voices.
    const E=[28,52,59,62,66], C=[24,52,55,59,62], G=[31,50,55,59,69],
          D=[26,50,57,64,66], A=[33,52,55,60,71], B=[35,54,59,62,69];
    const harmony=[E,E,C,C,D,E,C,G,D,E,C,A,G,D,C,B,E,C,E,E];
    for(let bar=0;bar<harmony.length;bar++){
      const t=bar*2,ch=harmony[bar],full=t>=10&&t<32;
      ch.slice(1).forEach((n,i)=>pad(t-.31+i*.034,n,full?.082:.104,3.03,[-.63,.52,-.35,.71][i]));
      if(t<6 || t>=32){
        bass(t+.04,ch[0],.24,1.97);
        if(t<4||t==32){
          note(t+.25,ch[2]+12,.12,-.35,2.15);note(t+.75,ch[4]+12,.105,.49,1.91);
          note(t+1.5,ch[3]+12,.11,-.16,1.72);
        }
        continue;
      }
      const groove=t>=18&&t<32;
      const steps=groove?[0,3,4,6,7]:[0,3,5];
      for(const step of steps){
        bass(t+step*.25+.043,ch[0]+(step==7?12:0),step? .278:.354,step==0?.64:step==3&&!groove?.44:.218);
      }
      if(t>=10){
        kick(t,.67);kick(t+1,.57);
        if(groove) {kick(t+.75,.36);kick(t+1.75,.39);}
        clap(t+.50,.195);clap(t+1.50,.218);
      }
      for(let i=0;i<16;i++){
        if(t<10&&i%4!=2)continue;
        if(t<24&&i%2)continue;
        const velocity=i%4==2?.102:i%2?.036:.052;
        tap(t+i*.125+(i%2?.013:0),velocity,.48*sin(i*4.9),i==14);
      }
      const arp=bar%2?[1,3,4,2,1,3,4,3]:[1,2,4,3,1,2,3,4];
      for(let j=0;j<8;j++){
        if(t<10&&j%2==0)continue;
        if(t>=10&&t<18&&j%4==1)continue;
        const high=j===2||j===5;
        const f=ch[arp[j]]+(high?12:0);
        note(t+j*.25,f,high?.118:.084,.58*cos(j*1.71),high?1.37:.85);
      }
    }
    drop(.18,28);breathe(.55,.146,.74);
    breathe(5.72,.256,1.62);drop(5.90,24);signature(5.9);
    note(7.5,83,.125,.28);note(8.25,81,.125,-.27);note(9.25,78,.148,.34);
    for(const [t,v] of [[10,.29],[11.86,.154],[13.5,.109],[15,.204],[16.6,.16],[18,.27],[20.42,.19],[22.6,.16],[25,.31],[32,.32],[35.86,.21]])breathe(t,v,t===32?1.39:.8);
    for(const t of [10,18,25,32,36])drop(t,t==25?31:28);
    // Short dry tactile sound for the actual button and its acknowledgement.
    tap(12.25,.225,.06);note(12.25,66,.09,0,.18);note(12.68,83,.109,.14,.77);
    for(let j=1;j<=5;j++){let t=25.1+j*1.14;tap(t,.142,j%2?.31:-.31);breathe(t,.076,.33);}
    signature(36);note(37.5,83,.103,-.28,2.45);note(37.875,78,.095,.39,1.9);note(38.125,76,.108,0,1.7);
  }
  // Stereo quarter/dotted-eighth returns and a diffuse, damped room.
  const returns=[.0233,.0317,.0401,.0471,.0579,.0637,.0773,.0899];
  for(let c=0;c<8;c++){
    const delay=Math.round(returns[c]*rate);
    const room=new Float32Array(delay);let damp=0;
    for(let i=0;i<N;i++){
      const idx=i%delay,wet=room[idx];damp+=.36*(wet-damp);
      room[idx]=send[i]+damp*(.78-.026*c);
      (c%2?L:R)[i]+=wet*.107;
    }
  }
  const dv=Buffer.alloc(N*6+44);
  dv.write("RIFF");dv.writeUInt32LE(dv.length-8,4);dv.write("WAVEfmt ",8);dv.writeUInt32LE(16,16);
  dv.writeUInt16LE(1,20);dv.writeUInt16LE(2,22);dv.writeUInt32LE(rate,24);dv.writeUInt32LE(rate*6,28);
  dv.writeUInt16LE(6,32);dv.writeUInt16LE(24,34);dv.write("data",36);dv.writeUInt32LE(N*6,40);
  let dcL=0,dcR=0;
  for(let i=0;i<N;i++){
    let l=L[i]+(send[i-18000]||0)*.23+(send[i-36000]||0)*.12,r=R[i]+(send[i-24000]||0)*.19+(send[i-42000]||0)*.097;
    dcL+=.0019*(l-dcL);dcR+=.0019*(r-dcR);
    const amp=curve(i/(rate*.075))*curve((N-i)/(rate*(sting?.93:1.27)))*.90*8388607;
    dv.writeIntLE(floor(amp*tanh((l-dcL)*1.64)),44+i*6,3);
    dv.writeIntLE(floor(amp*tanh((r-dcR)*1.64)),47+i*6,3);
  }
  writeFileSync(sting?"work/logo.wav":"work/music.wav",dv);
}
mkdirSync('work',{recursive:true});make(true);make(false);

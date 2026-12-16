// Run with node presentation/generate-pptx.js after npm ci.
// The local HTML deck supplies the illustrations, fan data and timed notes.
const fs = require('node:fs'), path = require('node:path'), vm = require('node:vm');
const Pptx = require('pptxgenjs'), JSZip = require('jszip'), {Resvg} = require('@resvg/resvg-js');
const html = fs.readFileSync(path.join(__dirname,'index.html'),'utf8');
const art = {};
const source = html.slice(html.indexOf('const C={'),html.indexOf('const slides=['));
const {notes,pq} = vm.runInNewContext(source+'\n;({notes,pq})',{
  document:{getElementById:id=>art[id]={}}
},{timeout:2000});
const ppt = new Pptx();
ppt.layout='LAYOUT_WIDE';
ppt.author='Mini Wind Tunnel Project';
ppt.subject='Class project proposal';
ppt.title='Mini Wind Tunnel | 1:43';
ppt.theme={headFontFace:'Arial',bodyFontFace:'Arial',lang:'en-US'};
const navy='0B1926', paper='F2F1EB', cyan='49D6E5', orange='F98E52', teal='147C89';
let s,fg,muted,accent,rule,n=0;
// Positions use the HTML's 1600 x 900 canvas. Text sizes are in points.
const area=(x,y,w,h)=>({x:x/120,y:y/120,w:w/120,h:h/120});
function txt(str,x,y,w,h,pt=14,color=fg,bold=false,align='left'){
  s.addText(str,{...area(x,y,w,h),fontFace:'Arial',fontSize:pt,color,bold,align,
    margin:0,valign:'middle',paraSpaceAfter:0,paraSpaceBefore:0,objectName:str.slice(0,48)});
}
function rect(x,y,w,h,color,name='Divider'){
  s.addShape(ppt.ShapeType.rect,{...area(x,y,w,h),fill:{color},line:{transparency:100},objectName:name});
}
function start(section,kicker,title,foot){
  const dark=++n%2===1;
  s=ppt.addSlide(); s.background={color:dark?navy:paper};
  fg=dark?paper:navy;muted=dark?'B2C7D1':'486271';accent=dark?cyan:teal;rule=dark?'314754':'C7D2CE';
  s.addNotes(notes[n-1].join('\n\n'));
  rect(80,52,34,3,accent);rect(76,65,27,3,accent);
  txt('A E R O   /   M I N I',129,44,320,32,10,fg,true);
  txt(section.toUpperCase(),770,44,754,32,10,muted,true,'right');
  txt(kicker.toUpperCase(),76,103,1448,34,12,accent,true);
  if(title)txt(title,74,141,1460,85,35,fg,true);
  txt(foot,76,837,1335,41,10,muted);
  txt(String(n).padStart(2,'0')+' / 10',1410,837,114,41,10,muted,true,'right');
  rect(0,896,n*160,4,accent,'Progress');
}
function image(id,x,y,w){
  const raw=art[id+'-art'].innerHTML;
  const [,a,b]=raw.match(/viewBox="0 0 (\d+) (\d+)"/);
  const svg=raw.replace('<svg ', '<svg width="'+a+'" height="'+b+'" font-family="Arial" ')
    .replaceAll('class="flow"','stroke-dasharray="9 15"')
    .replace(/ aria-label="[^"]*"/,'').replace(/&(?!(?:amp|lt|gt|quot|apos);)/g,'&amp;');
  const data='data:image/svg+xml;base64,'+Buffer.from(svg).toString('base64');
  s.addImage({data,...area(x,y,w,w*b/a),objectName:id+' diagram',altText:raw.match(/aria-label="([^"]+)"/)[1]});
}
function col(x,y,w,label,title,body){
  txt(label,x,y,w,30,10.5,accent,true);
  txt(title,x,y+38,w,42,16,fg,true);
  txt(body,x,y+86,w,92,13,muted);
}
function row(i,x,y,w,title,body){
  rect(x,y,w,2,rule);
  txt('0'+i,x,y+16,55,40,12,accent,true);
  txt(title,x+54,y+14,w-54,42,16,fg,true);
  txt(body,x+54,y+58,w-58,83,13,muted);
}
start('Engineering proposal  /  Class project','Small scale. Measurable forces.','',
 'Concept    →    Build    →    Calibrate    →    Compare');
txt('Mini',70,147,690,110,65,fg,true);
txt('Wind Tunnel',70,249,760,119,65,fg,true);
txt('A portable platform for measuring drag and downforce on a 1:43 model car.',76,398,502,117,17,muted);
image('hero',594,345,1002);
[['12–14 m/s','TARGET SPEED'],['1 mN','FORCE TARGET'],['NT$5,000','BUDGET CAP']].forEach(([v,k],i)=>{
  let x=76+210*i;rect(x,688,180,2,rule);txt(v,x,701,205,58,20,fg,true);txt(k,x,762,200,32,10,muted,true);
});
start('The question','Why build it','',
 'Learning goal    /    Connect fluid mechanics, fabrication and experimental evidence.');
txt('Does adding a wing increase\nboth drag and downforce?',74,142,1450,146,36,fg,true);
rect(76,325,910,355,'E5E9E3','Test conditions');image('force',76,325,910);
txt('A    Baseline car        →        B    Same car with a rear wing',76,701,930,75,16,fg,true);
txt('ONE CONTROLLED EXPERIMENT',1030,316,490,43,11,accent,true);
txt('Same car. One rear wing.\nWhat changes?',1030,372,500,100,20,fg,true);
rect(1030,493,490,2,rule);
txt('Hold airspeed constant. Change one feature. Compare repeated force measurements.',1030,505,488,115,14,muted);
txt('10 m/s for a class demonstration\n12 m/s or higher for coefficients',1030,640,495,79,14,fg,true);
txt('Coefficient estimates require calibration and acceptance tests. Results apply to the model.',1030,729,490,80,12,muted);
start('Design targets','The brief','Four targets for a classroom wind tunnel',
 'Test section    /    168 × 126 × 336 mm      •      1:43 model car');
[
 ['AIR SPEED','12–14 m/s','A useful signal','Demonstrate at 10 m/s. Estimate coefficients from 12 m/s after validation.'],
 ['FORCE','1 mN','Repeatable readings','Limit drift and repeatability error to 1 mN, about 0.1 gram-force.'],
 ['PORTABILITY','3 modules','Classroom setup','A 1.744 m duct needs about 3 m of clear space. Allow 20–30 minutes plus warm-up.'],
 ['COST','NT$5,000','Spending cap','Use school tools, scrap and a reused power supply. Confirm fan prices first.']
].forEach(([k,v,t,b],i)=>{
 const x=76+368*i;rect(x,301,340,2,rule);txt('0'+(i+1)+'  /  '+k,x,321,340,40,12,accent,true);
 txt(v,x-2,384,358,103,39,fg,true);txt(t,x,503,353,56,16,fg,true);txt(b,x,563,327,138,14,muted);
});
rect(76,733,1448,2,rule);txt('Flow targets     ±1% speed stability     /     ±2% spatial uniformity',76,746,1060,58,16,fg,true);
txt('PENDING VALIDATION',1150,746,370,58,12,accent,true,'right');
start('Aerodynamic design','The air path','Pull clean air past the car',
 'Air path adapted from project figures M1–M3    /    Schematic');
txt('Downstream fans draw air through four stages.',76,225,1450,52,17,muted);
image('path',282,279,1040);
[
 ['01  /  CONDITION','Straighten the flow','Honeycomb and two screens reduce swirl and even out incoming air.'],
 ['02  /  ACCELERATE','6:1 contraction','The inlet narrows smoothly to a 168 × 126 mm passage.'],
 ['03  /  MEASURE','Clear test section','The car sits above a sealed balance. Pressure taps allow speed estimates.'],
 ['04  /  EXHAUST','Diffuser and fans','The diffuser slows airflow before it reaches four 120 mm fans.']
].forEach((a,i)=>col(76+i*368,654,340,...a));
start('Mechanical design','Designed for school tools','Three modules for transport and setup',
 'Check the laser bed size before cutting. Two oversized PET sheets may need hand cutting.');
txt('The balance travels separately from the fan assembly.',76,225,1450,52,17,muted);
image('mechanic',246,271,1108);
[
 ['01   /   716 × 502 × 413 mm','Inlet and contraction','Laser-cut plywood ribs and spines support the curved 1 mm PET walls.'],
 ['02   /   336 × 190 × 300 mm','Test section and balance','Acrylic walls and a sealed roof hatch allow access. A transport lock protects the cells.'],
 ['03   /   752 × 252 × 336 mm','Diffuser and fans','Flat plywood panels support a bolted fan plate. Slip sleeves join the modules.']
].forEach((a,i)=>col(76+i*491,625,456,...a));
// Native charts include their Excel data. Scatter series share x coordinates.
function chart(fan,x,y,w,h){
 const knots=pq.map(([q,p])=>[q*4/3600/(.168*.126),p]);
 const speed=fan?[...new Set([...knots.map(k=>k[0]),...Array.from({length:37},(_,i)=>i/2),14.8])].sort((a,b)=>a-b):Array.from({length:15},(_,i)=>i);
 function pressure(u){
   const j=Math.max(1,knots.findIndex(([v])=>u<=v));
   const [a,b]=knots[j-1],[c,d]=knots[j];
   return b+(d-b)*(u-a)/(c-a);
 }
 const curves=fan?[['Four fans at full power',pressure],['Estimated system loss',u=>94.1*(u/14.8)**2]]:
  [['Drag',u=>.2394*u*u],['Vertical force magnitude',u=>.2052*u*u]];
 const data=curves.map(([name,fn])=>({name,values:speed.map(u=>+fn(u).toFixed(4))}));
 if(fan)data.unshift({name:'Speed (m/s)',values:speed});
 else data.forEach(d=>d.labels=speed.map(String));
 s.addChart(fan?ppt.ChartType.scatter:ppt.ChartType.line,data,{
  ...area(x,y,w,h),objectName:fan?'Fan operating point':'Predicted model forces',
  showLegend:true,legendPos:'t',legendFontSize:11,legendColor:navy,
  chartColors:fan?['476880','1191A0']:['168698','DE7537'],
  showLine:true,lineSize:2.4,lineDataSymbol:'none',lineSmooth:false,
  catAxisLabelFontSize:10,valAxisLabelFontSize:10,catAxisLabelColor:muted,valAxisLabelColor:muted,
  showCatAxisTitle:true,catAxisTitle:'Test-section speed (m/s)',catAxisTitleFontSize:11,
  showValAxisTitle:true,valAxisTitle:fan?'Pressure (Pa)':'Force (mN)',valAxisTitleFontSize:11,
  ...(fan ? {catAxisMinVal:0,catAxisMaxVal:20,catAxisMajorUnit:5} : {}),
  valAxisMinVal:0,valAxisMaxVal:fan?300:50,valAxisMajorUnit:fan?100:10,
  catAxisLineColor:'8BA3AC',valAxisLineColor:'8BA3AC',catAxisMajorTickMark:'none',valAxisMajorTickMark:'none',
  catAxisLabelRotate:0,catAxisLabelFrequency:2,catAxisLabelFormatCode:'0',
  valAxisLabelFormatCode:'0',catAxisOrientation:'minMax',valAxisOrientation:'minMax',
  catAxisLabelPos:'low',valAxisLabelPos:'low',catAxisTitleColor:muted,valAxisTitleColor:muted,
  valGridLine:{color:'CEDBD8',size:.7},catGridLine:{style:'none'},showValue:false,showMarker:false
 });
}
start('Measurement design','The hardest part','Measure tens of millinewtons',
 'Series balance adapted from figure M4    /    Sealed box with 0.3 mm clearance at the stops');
txt('TWO LOAD CELLS IN SERIES',76,265,700,44,12,accent,true);
image('balance',79,309,676);
txt('PREDICTED FORCES',815,265,395,44,12,accent,true);
txt('F = ½ρU²AC',1210,265,313,44,16,navy,true,'right');
chart(false,790,316,740,355);
txt('The bolted assembly avoids sliding friction.',76,686,700,45,15,fg,true);
txt('Apply known loads to calibrate both axes together. Check zero before and after each run.',76,735,670,79,14,muted);
txt('At 12 m/s, 1 mN is 2.9% of predicted drag.',811,686,718,45,15,fg,true);
txt('Estimated drag is 34 mN. Assumptions include ρ = 1.2 kg/m³, frontal area 0.00114 m², Cd = 0.35 and |Cl| = 0.30.',811,735,703,80,12.5,muted);
start('Electronics and control','Calibrated speed feedback','Control the speed and record the forces',
 'A hardware emergency stop cuts 12 V. Guards cover the fans. Opening the hatch stops the fans.');
image('electronics',76,278,1448);
rect(76,653,1448,2,rule);
[['01   /   ZERO','30 seconds'],['02   /   SETTLE','Ramp + 60 s'],['03   /   RECORD','30 seconds'],['04   /   RE-ZERO','Within 2 min'],['VALIDITY CHECK','Flag drift >1 mN']].forEach(([k,v],i)=>{
 txt(k,76+293*i,680,285,39,11,accent,true);txt(v,76+293*i,729,288,64,18,fg,true);
});
start('Feasibility and validation','Prove it in stages','The predicted top speed leaves a 6% margin',
 'Fan curve adapted from M6    /    An estimated 15% increase in system loss reduces predicted speed to about 13.8 m/s.');
txt('FAN PRESSURE AND TUNNEL LOSSES',76,240,738,46,12,accent,true);
chart(true,64,297,714,322);
txt('14.8 m/s',76,632,290,73,29,fg,true);
txt('Predicted maximum at full power\nTarget speed of 14 m/s',360,628,430,85,14,muted);
row(1,813,256,711,'Test one fan before buying four','Check for smooth speed control. If the test fails, price and evaluate the alternative PFC1212DE fan.');
row(2,813,418,711,'Verify the 1 mN target on the bench','Test drift and repeatability. Calibrate the pressure sensors against a water manometer.');
row(3,813,580,711,'Validate the assembled tunnel','Check top speed, ±1% stability and ±2% uniformity over 50 points at 10 m/s. Test vibration and leaks.');
rect(76,750,1448,66,'E3E9E3','Fallback');txt('If speed falls short, report the measured limit. Validated runs at 12 m/s or above can still support coefficient estimates.',99,754,1400,58,13,fg,true);
start('Delivery plan','Resources and sequence','Spend carefully and validate early',
 'The low-cost estimate assumes access to school tools, scrap materials and a reused power supply.');
txt('ESTIMATED PARTS COST   /   NT$',76,263,660,39,12,accent,true);
txt('3,490–7,580',73,313,685,94,39,fg,true);
const costs=[['Fans*',1000,cyan],['Body and flow parts',1000,'6C9EAE'],['Sensors and calibration',570,'A1BDC3'],['Control and wiring',350,orange],['Fixtures and feet',490,'D9C7A7'],['Car',80,'567180']];
let pos=76;
costs.forEach(([k,v,c],i)=>{
 const width=v*618/3490;rect(pos,433,width-2,23,c,k);pos+=width;
 const x=76+i%2*323,y=486+Math.floor(i/2)*54;
 rect(x,y+14,12,12,c,k);txt(k,x+22,y,230,38,11.5,fg);txt(v.toLocaleString('en-US'),x+240,y,65,38,11.5,fg,true,'right');
});
rect(76,661,630,2,rule);
txt('NT$5,000 cap   /   NT$1,510 left at the low estimate',76,677,664,55,14,orange,true);
txt('*The fan price is a placeholder. Confirm the QFR quote and total before committing funds.',76,739,623,78,13,muted);
txt('PROPOSED SCHEDULE   /   8–9 WEEKS',766,263,755,39,12,accent,true);
for(let i=0;i<9;i++){
 txt('W'+(i+1),984+60*i,326,60,33,10,muted,true,'center');
 rect(984+60*i,370,1,332,rule);
}
[['Car and fan trial',0,2],['Bench electronics',2,2],['Fabricate body',2,2],['Assemble balance',4,2],['Calibrate',6,1],['Demo and buffer',7,2]].forEach(([label,a,d],i)=>{
 const y=375+55*i;txt(label,766,y,213,41,12.5,fg);
 rect(986+60*a,y+12,60*d-4,17,i===5?orange:i%2?cyan:'6797AC',label);
});
txt('Before balance assembly, verify 1 mN repeatability and calibrate the speed sensor. Body fabrication can overlap bench tests.',766,724,754,94,13,muted);
start('The proposal','The outcome','','Source    /    build_plan_mini.md and project engineering figures    •    All performance values are estimates or targets.');
txt('Build the tunnel.\nTest the wing. Explain the trade-off.',75,142,1454,147,35,fg,true);
row(1,76,335,710,'Portable hardware','Deliver a three-module tunnel with guarded fans, a sealed balance and a setup guide.');
row(2,76,493,710,'Calibrated measurements','Provide CSV records of speed and forces, acceptance results and an uncertainty assessment.');
row(3,76,651,710,'The same car with and without a wing','Compare drag and downforce at the same speed. Demonstrate airflow in a separate run.');
rect(856,335,668,468,navy,'Approval panel');
txt('APPROVAL REQUESTED',894,364,580,44,12,cyan,true);
txt('Approve the staged build.\nCap spending at NT$5,000.',894,421,606,125,25,paper,true);
txt('Allow 8–9 weeks, access to the school laser cutter and 3D printer, and use of a recycled power supply.',894,551,580,105,14,'CCDDE1');
rect(894,676,588,2,'365261');
txt('Start with one fan and the measurement bench. Proceed once tests pass and quotes fit the cap.',894,690,585,91,14,paper,true);

// Replace Node's SVG preview placeholders with real PNGs for older readers.
async function save(){
 const zip=await JSZip.loadAsync(await ppt.write({outputType:'nodebuffer'}));
 for(const file of zip.file(/^ppt\/media\/.*\.svg$/)){
   const png=file.name.replace(/-(\d+)\.svg$/,(_,i)=>'-'+(Number(i)-1)+'.png');
   if(!zip.file(png))throw Error('Unexpected SVG preview name '+png);
   const raster=new Resvg(await file.async('string'),{fitTo:{mode:'width',value:2600},font:{defaultFontFamily:'Arial'}});
   zip.file(png,raster.render().asPng());
 }
 const out=path.join(__dirname,'mini-wind-tunnel.pptx');
 fs.writeFileSync(out,await zip.generateAsync({type:'nodebuffer',compression:'DEFLATE'}));
 console.log(out);
}
save().catch(err=>{console.error(err);process.exitCode=1});

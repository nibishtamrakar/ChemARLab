using System;
class Program {
 static void Check(bool valid,string name) { if(!valid) throw new Exception(name); Console.WriteLine("PASS: "+name); }
 static void Main() {
  var m=new NeutralizationModel();
  var dose=new DoseSelection();
  Check(!dose.TryBegin(m),"zero dose cannot pour");
  dose.TryIncrease(m,10);dose.TryIncrease(m,10);dose.TryIncrease(m,1);
  Check(dose.VolumeMl==2.1 && m.AddedBaseMl==0,"selecting 2.1 mL does not change mixture");
  dose.Clear();Check(dose.VolumeMl==0 && m.AddedBaseMl==0,"clear only removes selected amount");
  dose.TryIncrease(m,250);Check(dose.TryBegin(m),"confirm starts selected pour");
  Check(!dose.TryBegin(m) && !dose.TryIncrease(m,1),"duplicate confirm and dose changes blocked during pour");
  dose.Clear();Check(dose.VolumeMl==25,"clear blocked during pour");
  Check(!dose.Complete(m,false) && dose.VolumeMl==25 && m.AddedBaseMl==0,"cancel preserves dose without adding");
  Check(dose.TryBegin(m) && dose.Complete(m,true) && m.AtEquivalence && dose.VolumeMl==0,"retry commits full dose once");
  Check(!dose.Complete(m,true) && m.AddedBaseMl==25,"duplicate completion cannot double dose");
  Check(!dose.TryIncrease(m,501) && dose.TryIncrease(m,500),"pending dose respects remaining capacity");
  Check(!dose.TryIncrease(m,int.MaxValue),"oversized selection rejected");
  dose.Reset();m.Reset();

  Check(Math.Abs(m.PH-1)<0.01,"initial pH 1.00");
  m.TryAdd(125); Check(Math.Abs(m.PH-1.48)<0.01,"12.5 mL: pH 1.48");
  m.TryAdd(125); Check(m.AtEquivalence && Math.Abs(m.PH-7)<1e-10,"25 mL: equivalence pH 7");
  m.TryAdd(125); Check(Math.Abs(m.PH-12.30)<0.01,"37.5 mL: pH 12.30");
  m.Reset(); for(int i=0;i<250;i++) CheckStep(m.TryAdd(1));
  Check(m.AddedBaseMl==25 && m.AtEquivalence,"250 small additions reach exact equivalence");
  m.TryAdd(1); Check(m.PH>10 && !m.AtEquivalence,"0.1 mL overshoot is basic");
  m.Reset(); double last=m.PH; for(int i=0;i<750;i++){CheckStep(m.TryAdd(1)); CheckStep(m.PH>=last && !double.IsNaN(m.PH));last=m.PH;}
  Check(m.TotalVolumeMl==100 && !m.TryAdd(1),"capacity limit blocks extra addition");
  Check(!m.TryAdd(-1) && !m.TryAdd(0) && !m.TryAdd(int.MaxValue),"invalid additions rejected");
  m.Reset(); Check(m.AddedBaseMl==0 && m.TotalVolumeMl==25 && Math.Abs(m.PH-1)<0.01,"reset restores starting state");
  CheckStep(m.TryAdd(745)); Check(!m.TryAdd(10) && m.AddedBaseMl==74.5,"oversized step is rejected without partial addition");
 }
 static void CheckStep(bool value){if(!value)throw new Exception("increment or monotonicity failed");}
}
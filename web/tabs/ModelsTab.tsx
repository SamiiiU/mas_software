"use client";
// Models tab: the six queuing models, their steps, and graphs comparing them.
import { useState } from "react";
import { api, num, short, val, whole, type Curve, type ModelAnswer, type Params } from "@/lib/api";
import { Card, ErrorBox, Field, Select, Table } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { Bars, MultiLines } from "@/components/charts";
import { useRunOnOpen } from "@/components/shared";

export function ModelsTab({ params }: { params: Params | null }) {
  // Starts with the values calculated from the data
  const [form, setForm] = useState({
    lambda: short(params?.lambda ?? 0.1),
    mu: short(params?.mu ?? 0.125),
    sdA: short(params?.sdInterArrival ?? 10),  // standard deviation of inter-arrival times
    sdS: short(params?.sdService ?? 8),        // standard deviation of service times
    c: "2",
  });
  const [models, setModels] = useState<ModelAnswer[]>([]); // one answer per model
  const [curve, setCurve] = useState<Curve[]>([]);         // Wq as utilisation grows
  const [stepsFor, setStepsFor] = useState("M/M/1");
  const [error, setError] = useState("");
  const { go, loader, id } = useLoading();
  const set = (key: keyof typeof form) => (value: string) => { setForm({ ...form, [key]: value }); setModels([]); setCurve([]); };

  async function run(auto = false) {
    try {
      const request = { lambda: val(form.lambda, "Lambda"), mu: val(form.mu, "Mu"), sdA: val(form.sdA, "SD of inter-arrival"), sdS: val(form.sdS, "SD of service"), c: whole(form.c, "Servers") };
      const loading = ["Calculating queuing models", `Lambda = ${form.lambda}, Mu = ${form.mu}`, `SD inter-arrival = ${form.sdA}, SD service = ${form.sdS}, servers = ${form.c}`, "M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c"];

      await go(auto ? null : loading, async () => {
        const answers = await api<ModelAnswer[]>("models", request);
        // the same error for every model means the input itself is wrong
        if (answers.every((a) => a.error && a.error === answers[0].error)) throw new Error(answers[0].error ?? "");
        const points = await api<Curve[]>("curve", request);
        return () => { setModels(answers); setCurve(points); setError(""); };
      });
    } catch (e) {
      setModels([]);
      setCurve([]);
      setError((e as Error).message);
    }
  }
  useRunOnOpen(() => run(true));

  const solved = models.filter((m) => m.result);
  const chosen = models.find((m) => m.name === stepsFor);
  const c = form.c;

  return (
    <>
      <Card title="Queuing models">
        <div className="row">
          <Field label="Lambda" value={form.lambda} onChange={set("lambda")} />
          <Field label="Mu (one server)" value={form.mu} onChange={set("mu")} />
          <Field label="SD of inter-arrival (σa)" value={form.sdA} onChange={set("sdA")} />
          <Field label="SD of service (σs)" value={form.sdS} onChange={set("sdS")} />
          <Field label="Servers c (multi)" value={form.c} onChange={set("c")} />
        </div>
        <p className="note">SD = standard deviation. Ca = σa x Lambda and Cs = σs x Mu are calculated for you (C = SD / mean).</p>
        {loader}
        <button onClick={() => run()}>Calculate</button>
        <ErrorBox text={error} />
      </Card>

      {models.length > 0 && (
        <Card key={`r${id}`} title="Results">
          <Table
            head={["Model", "Rho", "Lq", "Wq", "W", "L", "Idle", "Type"]}
            rows={models.map((m) => m.result
              ? [m.name, ...[m.result.rho, m.result.lq, m.result.wq, m.result.w, m.result.l, m.result.idle].map((x) => num(x)), m.result.isApproximation ? "Approximate" : "Exact"]
              : [m.name, "-", "-", "-", "-", "-", "-", m.error ?? ""])}
          />
          <Select label="Show steps for" value={stepsFor} onChange={setStepsFor} options={models.map((m) => [m.name, m.name])} />
          <ol>{chosen?.result ? chosen.result.steps.map((s) => <li key={s}><code>{s}</code></li>) : <li>{chosen?.error}</li>}</ol>
        </Card>
      )}

      {solved.length > 0 && (
        <div key={`g${id}`} className="grid2">
          <Card title="Waiting time by model (Wq and W)">
            <Bars label="Wq and W by model" data={solved.map((m) => ({ Model: m.name, Wq: m.result!.wq, W: m.result!.w }))} x="Model" series={["Wq", "W"]} />
          </Card>
          <Card title="Customers by model (Lq and L)">
            <Bars label="Lq and L by model" data={solved.map((m) => ({ Model: m.name, Lq: m.result!.lq, L: m.result!.l }))} x="Model" series={["Lq", "L"]} />
          </Card>
        </div>
      )}

      {curve.length > 0 && (
        <Card key={`c${id}`} title={`Wq as utilisation grows (servers: ${c})`}>
          <MultiLines
            label="Waiting time against utilisation"
            data={curve.map((p) => ({ Rho: num(p.rho, 2), [`M/M/${c}`]: p.m, [`M/G/${c}`]: p.mg, [`G/G/${c}`]: p.gg }))}
            x="Rho"
            series={[`M/M/${c}`, `M/G/${c}`, `G/G/${c}`]}
          />
          <details>
            <summary>Show numbers</summary>
            <Table head={["Rho", `M/M/${c}`, `M/G/${c}`, `G/G/${c}`]} rows={curve.map((p) => [num(p.rho, 2), num(p.m), num(p.mg), num(p.gg)])} />
          </details>
        </Card>
      )}

    </>
  );
}

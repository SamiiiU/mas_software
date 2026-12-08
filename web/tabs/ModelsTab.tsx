"use client";
// Models tab: the six queuing models, their steps, and graphs comparing them.
import { useState } from "react";
import { api, num, short, val, whole, type CostRow, type Curve, type ModelAnswer, type Params } from "@/lib/api";
import { Card, ErrorBox, Field, Select, Table, Tiles } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { Bars, Lines, MultiLines } from "@/components/charts";
import { useRunOnOpen } from "@/components/shared";

export function ModelsTab({ params }: { params: Params | null }) {
  // Starts with the values calculated from the data
  const [form, setForm] = useState({
    lambda: short(params?.lambda ?? 0.1),
    mu: short(params?.mu ?? 0.125),
    ca: short(params?.ca ?? 1),
    cs: short(params?.cs ?? 1),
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
      const request = { lambda: val(form.lambda, "Lambda"), mu: val(form.mu, "Mu"), ca: val(form.ca, "Ca"), cs: val(form.cs, "Cs"), c: whole(form.c, "Servers") };
      const loading = ["Calculating queuing models", `Lambda = ${form.lambda}, Mu = ${form.mu}`, `Ca = ${form.ca}, Cs = ${form.cs}, servers = ${form.c}`, "M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c"];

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
          <Field label="Ca" value={form.ca} onChange={set("ca")} />
          <Field label="Cs" value={form.cs} onChange={set("cs")} />
          <Field label="Servers c (multi)" value={form.c} onChange={set("c")} />
        </div>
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

      <CostModel form={form} />
    </>
  );
}

// ---------- Cost model: ETC = C1 x + C2 Ls ----------
function CostModel({ form }: { form: { lambda: string; mu: string; ca: string; cs: string } }) {
  const [cost, setCost] = useState({ c1: "10", c2: "5", model: "MMc" });
  const [rows, setRows] = useState<CostRow[]>([]);
  const [error, setError] = useState("");
  const { go, loader, id } = useLoading();
  const set = (key: keyof typeof cost) => (value: string) => { setCost({ ...cost, [key]: value }); setRows([]); };
  const name = { MMc: "M/M/c", MGc: "M/G/c", GGc: "G/G/c" }[cost.model];

  async function run() {
    try {
      const request = { lambda: val(form.lambda, "Lambda"), mu: val(form.mu, "Mu"), ca: val(form.ca, "Ca"), cs: val(form.cs, "Cs"), model: cost.model, c1: val(cost.c1, "C1"), c2: val(cost.c2, "C2") };
      await go(["Calculating the cost model", `ETC = C1 x + C2 Ls for ${name}`, `C1 = ${cost.c1} per server, C2 = ${cost.c2} per customer`, "Finding the cheapest number of servers"], async () => {
        const answer = await api<CostRow[]>("cost", request);
        return () => { setRows(answer); setError(""); };
      });
    } catch (e) {
      setRows([]);
      setError((e as Error).message);
    }
  }

  const best = rows.find((r) => r.cheapest);
  return (
    <>
      <Card title="Cost model">
        <p className="note">ETC = C1 x + C2 Ls. x = number of servers, C1 = cost of one server per unit time, Ls = average number of customers in the system, C2 = cost of one customer in the system per unit time. Uses Lambda, Mu, Ca and Cs from above.</p>
        <div className="row">
          <Field label="C1 (cost per server)" value={cost.c1} onChange={set("c1")} />
          <Field label="C2 (cost per customer)" value={cost.c2} onChange={set("c2")} />
          <Select label="Model" value={cost.model} onChange={set("model")} options={[["MMc", "M/M/c"], ["MGc", "M/G/c"], ["GGc", "G/G/c"]]} />
        </div>
        {loader}
        <button onClick={() => run()}>Find cheapest servers</button>
        <ErrorBox text={error} />
      </Card>

      {best && (
        <Card key={`cost${id}`} title={`Cost for each number of servers (${name})`}>
          <Tiles items={[["Cheapest number of servers", String(best.servers)], ["Lowest ETC", num(best.etc, 2)], ["Ls at that point", num(best.ls)]]} />
          <Table
            head={["Servers x", "Rho", "Ls", "C1 x", "C2 Ls", "ETC", ""]}
            rows={rows.map((r) => [r.servers, num(r.rho), num(r.ls), num(r.serverCost, 2), num(r.waitingCost, 2), num(r.etc, 2), r.cheapest ? "Cheapest" : ""])}
          />
          <Lines label="Total cost against number of servers" data={rows.map((r) => ({ Servers: r.servers, ETC: r.etc }))} x="Servers" y="ETC" format={(x) => num(x, 0)} />
          <p className="note">More servers raise the server cost (C1 x) but shorten the queue, which lowers the waiting cost (C2 Ls). The cheapest number of servers balances the two.</p>
        </Card>
      )}
    </>
  );
}

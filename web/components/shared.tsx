"use client";
// Pieces used by more than one tab.
import { useEffect, useState } from "react";
import { api, short, val, whole, type Bin, type CdfRow, type Params } from "@/lib/api";
import { Card, Field, Select, Table } from "@/components/ui";
import { Bars } from "@/components/charts";

// Runs once when a tab opens, so results and graphs appear straight away
export function useRunOnOpen(run: () => Promise<void>) {
  useEffect(() => {
    const timer = setTimeout(run, 0);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
}

// A histogram card. The counts are calculated in C#.
export function Histogram({ title, data }: { title: string; data: number[] }) {
  const [bins, setBins] = useState<Bin[]>([]);
  const key = JSON.stringify(data); // recalculate only when the numbers change
  useEffect(() => {
    let active = true;
    api<Bin[]>("histogram", { data: JSON.parse(key), classes: 6 })
      .then((b) => { if (active) setBins(b); })
      .catch(() => { if (active) setBins([]); });
    return () => { active = false; };
  }, [key]);
  return (
    <Card title={title}>
      {bins.length
        ? <Bars label={title} data={bins.map((x) => ({ Bin: x.class, Count: x.count }))} x="Bin" series={["Count"]} />
        : <p className="note">No data to show.</p>}
    </Card>
  );
}

// A CDF (cumulative probability) table card. The numbers are calculated in C#.
export function CdfCard({ title, data }: { title: string; data: number[] }) {
  const [rows, setRows] = useState<CdfRow[]>([]);
  const key = JSON.stringify(data);
  useEffect(() => {
    let active = true;
    api<CdfRow[]>("cdf", { data: JSON.parse(key), classes: 0 })
      .then((r) => { if (active) setRows(r); })
      .catch(() => { if (active) setRows([]); });
    return () => { active = false; };
  }, [key]);
  const f = (x: number) => x.toFixed(4);
  return (
    <Card title={title}>
      {rows.length
        ? <Table
            head={["Value", "Frequency", "Probability", "Cumulative (CDF)", "Random number range"]}
            rows={rows.map((r) => [r.value, r.frequency, f(r.probability), f(r.cumulative), `${f(r.rFrom)} - ${f(r.rTo)}`])}
          />
        : <p className="note">No data to show.</p>}
    </Card>
  );
}

// ---------- Simulation settings (used by Simulation and Compare) ----------

// Start value for Uniform a or b: mean -/+ sqrt(3) x SD (same mean and SD as the data), a not below 0
function uniformStart(mean: number | undefined, sd: number | undefined, side: number, fallback: number) {
  if (mean === undefined || sd === undefined) return String(fallback);
  return String(Number(Math.max(0, mean + side * Math.sqrt(3) * sd).toFixed(2)));
}

const TIME_TYPES: [string, string][] = [["poisson", "Poisson (M)"], ["normal", "Normal (G)"], ["uniform", "Uniform (G)"]];

export function useSimSettings(params: Params | null, customers: string) {
  const [form, setForm] = useState({
    n: customers, c: "1", runs: "10",
    arrivalKind: "poisson", arrivalMean: short(params?.meanInterArrival ?? 10), ca: short(params?.ca ?? 1),
    serviceKind: "poisson", serviceMean: short(params?.meanService ?? 8), cs: short(params?.cs ?? 1),
    // Uniform U(a, b): starts with the range that has the same mean and SD as the data
    arrivalA: uniformStart(params?.meanInterArrival, params?.sdInterArrival, -1, 5), arrivalB: uniformStart(params?.meanInterArrival, params?.sdInterArrival, 1, 15),
    serviceA: uniformStart(params?.meanService, params?.sdService, -1, 4), serviceB: uniformStart(params?.meanService, params?.sdService, 1, 12),
    arrivalSeed: "12345", serviceSeed: "987654321", a: "16807", increment: "0", m: "2147483647",
  });
  const set = (key: keyof typeof form) => (value: string) => setForm({ ...form, [key]: value });

  // Turns the text boxes into the numbers the C# program expects (errors if a box is wrong)
  function request() {
    const lcg = (seed: string) => ({ seed: whole(seed, "Seed"), a: whole(form.a, "LCG a"), c: whole(form.increment, "LCG c"), m: whole(form.m, "LCG m") });
    const time = (kind: string, mean: string, cv: string, a: string, b: string, name: string) => kind === "uniform"
      ? { kind, mean: 0, cv: 0, a: val(a, `${name} a`), b: val(b, `${name} b`) }
      : { kind, mean: val(mean, `Mean ${name}`), cv: kind === "poisson" ? 1 : val(cv, `${name} variation`) };
    return {
      n: whole(form.n, "Customers"),
      c: whole(form.c, "Servers"),
      runs: whole(form.runs, "Replications"),
      arrival: time(form.arrivalKind, form.arrivalMean, form.ca, form.arrivalA, form.arrivalB, "Inter-arrival"),
      service: time(form.serviceKind, form.serviceMean, form.cs, form.serviceA, form.serviceB, "Service"),
      arrivalLcg: lcg(form.arrivalSeed),
      serviceLcg: lcg(form.serviceSeed),
    };
  }
  return { form, set, request };
}

export function SimSettings({ settings }: { settings: ReturnType<typeof useSimSettings> }) {
  const { form, set } = settings;
  return (
    <>
      <div className="row">
        <Field label="Customers" value={form.n} onChange={set("n")} />
        <Select label="Arrival times" value={form.arrivalKind} options={TIME_TYPES} onChange={set("arrivalKind")} />
        {form.arrivalKind === "uniform"
          ? <><Field label="Inter-arrival a (min)" value={form.arrivalA} onChange={set("arrivalA")} /><Field label="Inter-arrival b (max)" value={form.arrivalB} onChange={set("arrivalB")} /></>
          : <Field label="Mean inter-arrival" value={form.arrivalMean} onChange={set("arrivalMean")} />}
        {form.arrivalKind === "normal" && <Field label="Ca" value={form.ca} onChange={set("ca")} />}
        <Select label="Service times" value={form.serviceKind} options={TIME_TYPES} onChange={set("serviceKind")} />
        {form.serviceKind === "uniform"
          ? <><Field label="Service a (min)" value={form.serviceA} onChange={set("serviceA")} /><Field label="Service b (max)" value={form.serviceB} onChange={set("serviceB")} /></>
          : <Field label="Mean service" value={form.serviceMean} onChange={set("serviceMean")} />}
        {form.serviceKind === "normal" && <Field label="Cs" value={form.cs} onChange={set("cs")} />}
      </div>
      <div className="row">
        <Field label="Arrival seed" value={form.arrivalSeed} onChange={set("arrivalSeed")} />
        <Field label="Service seed" value={form.serviceSeed} onChange={set("serviceSeed")} />
        <Field label="LCG a" value={form.a} onChange={set("a")} />
        <Field label="LCG c" value={form.increment} onChange={set("increment")} />
        <Field label="LCG m" value={form.m} onChange={set("m")} />
      </div>
      <p className="note">X(n+1) = (a X + c) mod m, R = X / m. Poisson means exponential times: -mean ln(1 - R). Uniform: a + (b - a) R. Normal: mean + sd Z, with values below 0 set to 0.</p>
    </>
  );
}

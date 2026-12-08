// Talks to the C# program, plus small helpers for numbers and times.
// The UI only displays results. All calculations are done by the C# API.
export type Data = { arrivals: number[]; service: number[] };
export type Params = { lambda: number; mu: number; ca: number; cs: number; sdInterArrival: number; sdService: number; meanInterArrival: number; meanService: number };
export type Model = { lq: number; wq: number; w: number; l: number; rho: number; idle: number; isApproximation: boolean; steps: string[]; model: string };
export type ModelAnswer = { name: string; result: Model | null; error: string | null };
export type Chi = {
  rows: { class: string; observed: number; expected: number; contribution: number }[];
  statistic: number; df: number; critical: number; pValue: number; acceptH0: boolean; lowExpected: boolean;
};
export type Customer = { id: number; arrival: number; start: number; service: number; end: number; wait: number; inSystem: number; server: number; priority: number };
export type PriorityStat = { priority: number; customers: number; wq: number; w: number };
export type PriorityDraw = { customer: number; x: number; r: number; priority: number };
export type Sim = {
  customers: Customer[];
  events: { time: number; type: string; customer: number; queueLength: number; busyServers: number }[];
  servers: { server: number; busy: number; idle: number; utilisation: number }[];
  priorities: PriorityStat[];
  wq: number; w: number; lq: number; l: number; rho: number; duration: number;
};
export type Draw = { customer: number; xArrival: number; rArrival: number; gap: number; arrival: number; xService: number; rService: number; service: number };
export type CdfRow = { value: string; frequency: number; probability: number; cumulative: number; rFrom: number; rTo: number };
export type Bin = { class: string; count: number };
export type Curve = { rho: number; m: number; mg: number; gg: number };
export type Compare = { model: string; rows: { measure: string; formula: number; simulation: number; halfWidth: number; differencePercent: number }[] };

// "npm run dev" runs the screens on port 3000 and calls the C# program on 5199.
// The built app is served by the C# program itself, so it uses the same address.
const API = process.env.NODE_ENV === "development" ? "http://localhost:5199" : "";

export async function api<T>(path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API}/api/${path}`, body === undefined ? undefined : {
      method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body),
    });
  } catch {
    throw new Error("Cannot reach the C# program. Is it running?");
  }
  const json = await response.json().catch(() => null);
  if (!response.ok || json === null) throw new Error(json?.error ?? "The request failed.");
  return json as T;
}

// a blank or non-numeric box is an error, never 0
export const val = (s: string, name: string) => {
  const x = Number(s);
  if (s.trim() === "" || !Number.isFinite(x)) throw new Error(`${name} must be a number.`);
  return x;
};
// a whole number box
export const whole = (s: string, name: string) => {
  const x = val(s, name);
  if (!Number.isSafeInteger(x)) throw new Error(`${name} must be a whole number.`);
  return x;
};

// shorter input values
export const short = (x: number) => String(Number(x.toPrecision(8)));

export const num = (x: number, digits = 4) => x.toLocaleString("en-US", { maximumFractionDigits: digits });

// for the data table: HH:MM when exact, otherwise plain minutes so nothing is rounded
export const exactTime = (m: number) => (Number.isInteger(m) && m < 1440 ? clock(m) : String(m));

// minutes -> HH:MM
export const clock = (m: number) =>
  `${String(Math.floor(m / 60)).padStart(2, "0")}:${String(Math.round(m % 60)).padStart(2, "0")}`;

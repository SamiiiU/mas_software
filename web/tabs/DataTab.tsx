"use client";
// Data tab: edit the table, upload or download a CSV, see Lambda, Mu, Ca, Cs and histograms.
import { useState } from "react";
import { api, exactTime, num, type Data, type Params } from "@/lib/api";
import { Card, ErrorBox, Tiles } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { CdfCard, Histogram } from "@/components/shared";

type Props = { data: Data; params: Params | null; changeData: (d: Data) => Promise<void> };

// Table rows are kept as text while the user types: [arrival, service]
const toRows = (d: Data) => d.arrivals.map((a, i) => [exactTime(a), String(d.service[i])]);

export function DataTab({ data, params, changeData }: Props) {
  const [rows, setRows] = useState(() => toRows(data));
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const { go, loader } = useLoading();

  const toCsv = () => "ArrivalTime,ServiceTime_Min\n" + rows.map((r) => r.join(",")).join("\n");

  // Reads data (from the table, a file or the sample), checks it in C#, then uses it
  async function applyData(title: string, read: () => Promise<Data>) {
    try {
      await go([title, "Checking every row", "Calculating Lambda, Mu, Ca and Cs"], async () => {
        const d = await read();
        return () => { setRows(toRows(d)); changeData(d); setError(""); setMessage("Data applied."); };
      });
    } catch (e) {
      setError((e as Error).message);
      setMessage("");
    }
  }

  function editCell(row: number, column: number, value: string) {
    setMessage("");
    setRows(rows.map((r, i) => (i === row ? r.map((c, j) => (j === column ? value : c)) : r)));
  }

  function deleteRow(row: number) {
    setMessage("");
    setRows(rows.filter((_, i) => i !== row));
  }

  function downloadCsv() {
    const url = URL.createObjectURL(new Blob([toCsv()], { type: "text/csv" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = "mas-data.csv";
    link.click();
    URL.revokeObjectURL(url);
  }

  async function uploadCsv(input: HTMLInputElement) {
    const file = input.files?.[0];
    if (file) await applyData(`Reading ${file.name}`, async () => api<Data>("csv", { text: await file.text() }));
    input.value = "";
  }

  const gaps = data.arrivals.slice(1).map((x, i) => x - data.arrivals[i]);

  return (
    <>
      {loader}
      <Card title="Dataset">
        <p className="note">Starts with a 20-customer sample dataset. Edit the table or upload a CSV with ArrivalTime (HH:MM) and ServiceTime_Min columns, then apply.</p>
        <div className="row">
          <label className="button">Upload CSV<input type="file" accept=".csv" hidden onChange={(e) => uploadCsv(e.target)} /></label>
          <button onClick={() => applyData("Applying your changes", () => api<Data>("csv", { text: toCsv() }))}>Apply changes</button>
          <button onClick={() => setRows([...rows, ["", ""]])}>Add row</button>
          <button onClick={downloadCsv}>Download CSV</button>
          <button onClick={() => applyData("Loading the sample dataset", () => api<Data>("sample"))}>Reset to sample</button>
        </div>
        <ErrorBox text={error} />
        {message && <p role="status">{message}</p>}

        <div className="scroll tall">
          <table>
            <thead><tr><th>#</th><th>Arrival</th><th>Service (min)</th><th></th></tr></thead>
            <tbody>
              {rows.map((r, i) => (
                <tr key={i}>
                  <td>{i + 1}</td>
                  <td><input aria-label={`Arrival ${i + 1}`} value={r[0]} onChange={(e) => editCell(i, 0, e.target.value)} /></td>
                  <td><input aria-label={`Service ${i + 1}`} value={r[1]} onChange={(e) => editCell(i, 1, e.target.value)} /></td>
                  <td><button onClick={() => deleteRow(i)}>Delete</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>

      {params && (
        <Card title="Calculated from the data">
          <Tiles items={[
            ["Lambda (per min)", num(params.lambda, 6)],
            ["Mu (per min)", num(params.mu, 6)],
            ["Ca", num(params.ca)],
            ["Cs", num(params.cs)],
            ["Mean inter-arrival", num(params.meanInterArrival)],
            ["Mean service", num(params.meanService)],
            ["SD inter-arrival", num(params.sdInterArrival)],
            ["SD service", num(params.sdService)],
          ]} />
        </Card>
      )}

      {params && (
        <div className="grid2">
          <Histogram title="Inter-arrival times (min)" data={gaps} />
          <Histogram title="Service times (min)" data={data.service} />
        </div>
      )}

      {params && (
        <>
          <p className="note">CDF tables: probability = frequency / n, cumulative = running total. If a random number R falls in a range, the customer gets the value in that row (start of the range included, end not included).</p>
          <CdfCard title="CDF table: inter-arrival times (min)" data={gaps} />
          <CdfCard title="CDF table: service times (min)" data={data.service} />
        </>
      )}
    </>
  );
}

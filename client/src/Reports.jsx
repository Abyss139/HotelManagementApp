import { useEffect, useState } from "react";
import { useDialog } from "./useDialog";
import { createPortal } from "react-dom";
import { Icon } from "./Icon";
import { request } from "./Access";
import { dateAt, money } from "./rooms";
import { formatRevenueShare } from "./usage";

function ReportPrintModal({ report, close }) {
  const ref = useDialog();

  return createPortal(
    <dialog ref={ref} aria-labelledby="report-print-title" onCancel={close}>
      <header className="panel-title">
        <div>
          <h2 id="report-print-title">
            Báo cáo doanh thu tháng {String(report.month).padStart(2, "0")}/
            {report.year}
          </h2>
          <p>Doanh thu tiền phòng theo loại phòng đã chốt trên hóa đơn</p>
        </div>
        <button className="icon" onClick={close} aria-label="Đóng">
          <Icon name="close" />
        </button>
      </header>
      <div className="panel-content">
        <div className="tableWrap">
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Loại phòng</th>
                <th>Doanh thu</th>
                <th>Tỷ lệ</th>
              </tr>
            </thead>
            <tbody>
              {report.lines.map((line, i) => (
                <tr key={line.roomTypeId}>
                  <td>{i + 1}</td>
                  <td>Loại {line.roomTypeName}</td>
                  <td>{money.format(line.revenue)}</td>
                  <td>{line.percentage}%</td>
                </tr>
              ))}
              <tr>
                <td colSpan={2}>
                  <strong>Tổng cộng</strong>
                </td>
                <td>
                  <strong>{money.format(report.totalRevenue)}</strong>
                </td>
                <td>
                  <strong>{report.totalRevenue > 0 ? "100%" : "0%"}</strong>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <footer>
          <button className="btn" onClick={() => window.print()}>
            <Icon name="print" />
            In báo cáo (A4)
          </button>
          <button className="btn primary" onClick={close}>
            Hoàn tất
          </button>
        </footer>
      </div>
    </dialog>,
    document.body,
  );
}

export function ReportsView() {
  const [yearNow, monthNow] = dateAt().split("-").map(Number);
  const [month, setMonth] = useState(monthNow);
  const [year, setYear] = useState(yearNow);
  const [services, setServices] = useState(false);
  const [usageReport, setUsageReport] = useState(null);
  const [current, setCurrent] = useState(null);
  const [list, setList] = useState([]);
  const [printing, setPrinting] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  async function loadList() {
    try {
      setList(await request("revenue-reports"));
    } catch (e) {
      setError(e.message);
    }
  }

  useEffect(() => {
    loadList();
  }, []);

  async function generate(e) {
    e.preventDefault();
    setBusy(true);
    setError("");
    setNotice("");
    try {
      if (services) {
        setUsageReport(null);
        const lines = await request(
          "revenue-reports/services?month=" +
            Number(month) +
            "&year=" +
            Number(year),
        );
        const total = lines.reduce((sum, line) => sum + line.amount, 0);
        setUsageReport({ month, year, lines, total });
        return;
      }
      const rep = await request("revenue-reports", "POST", {
        month: Number(month),
        year: Number(year),
      });
      setCurrent(rep);
      setNotice(
        `Đã tổng hợp báo cáo tháng ${String(rep.month).padStart(2, "0")}/${rep.year}.`,
      );
      await loadList();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function openReport(id) {
    setError("");
    try {
      const rep = await request(`revenue-reports/${id}`);
      setCurrent(rep);
      setPrinting(rep);
    } catch (err) {
      setError(err.message);
    }
  }

  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Báo cáo doanh thu tháng</h1>
          <p>
            {services
              ? "Tổng hợp dịch vụ trên các hóa đơn đã thanh toán."
              : "Doanh thu theo loại phòng, không tính dịch vụ và cọc."}
          </p>
          <div className="flex flex-wrap gap-2 mt-2">
            {["Doanh thu tiền phòng", "Doanh thu dịch vụ"].map((label, i) => (
              <button
                key={label}
                className={services === !!i ? "btn primary" : "btn"}
                aria-pressed={services === !!i}
                disabled={busy}
                onClick={() => {
                  setServices(!!i);
                  setError("");
                  setNotice("");
                }}
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      </div>

      {notice && (
        <p role="status" className="bannerOk">
          {notice}
        </p>
      )}
      {error && (
        <p role="alert" className="bannerError">
          {error}
        </p>
      )}

      <form onSubmit={generate} className="tools">
        <div className="bar reportFilters">
          <label className="searchField">
            <span>Tháng</span>
            <select
              aria-label="Tháng báo cáo"
              value={month}
              onChange={(e) => setMonth(Number(e.target.value))}
            >
              {Array.from({ length: 12 }, (_, i) => i + 1).map((m) => (
                <option key={m} value={m}>
                  Tháng {m}
                </option>
              ))}
            </select>
          </label>
          <label className="searchField">
            <span>Năm</span>
            <input
              aria-label="Năm báo cáo"
              type="number"
              min="2000"
              max="2100"
              value={year}
              onChange={(e) => setYear(Number(e.target.value))}
            />
          </label>
          <button className="btn primary" disabled={busy}>
            <Icon name="bar_chart" />
            {busy ? "Đang tổng hợp…" : "Lập báo cáo tháng"}
          </button>
        </div>
      </form>

      {services ? (
        usageReport && (
          <section className="panelCard">
            <h3>
              Doanh thu dịch vụ tháng {usageReport.month}/{usageReport.year}
            </h3>
            <div className="tableWrap">
              <table>
                <thead>
                  <tr>
                    <th>STT</th>
                    <th>Dịch vụ</th>
                    <th>Đơn vị tính</th>
                    <th>Số lượng</th>
                    <th>Thành tiền</th>
                    <th>Tỷ lệ (%)</th>
                  </tr>
                </thead>
                <tbody>
                  {usageReport.lines.map((s, i) => (
                    <tr key={s.serviceId}>
                      <td>{i + 1}</td>
                      <td>{s.name}</td>
                      <td>{s.unit}</td>
                      <td>{s.quantity}</td>
                      <td>{money.format(s.amount)}</td>
                      <td>{formatRevenueShare(s.amount, usageReport.total)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {!usageReport.lines.length && <p>Không có dịch vụ trong kỳ.</p>}
            <strong>
              Tổng doanh thu dịch vụ: {money.format(usageReport.total)}
            </strong>
          </section>
        )
      ) : (
        <>
          {current && (
            <div className="panelCard mt-4">
              <div className="flex flex-wrap items-center justify-between gap-3 mb-3">
                <div>
                  <h3 className="m-0">
                    Báo cáo doanh thu tháng{" "}
                    {String(current.month).padStart(2, "0")}/{current.year}
                  </h3>
                  <p className="muted">
                    Tổng doanh thu tiền phòng:{" "}
                    <strong>{money.format(current.totalRevenue)}</strong>
                  </p>
                </div>
                <button className="btn" onClick={() => setPrinting(current)}>
                  <Icon name="print" />
                  Xem trước và in
                </button>
              </div>

              <div className="tableWrap">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th>
                      <th>Loại phòng</th>
                      <th>Doanh thu</th>
                      <th>Tỷ lệ (%)</th>
                    </tr>
                  </thead>
                  <tbody>
                    {current.lines.map((line, i) => (
                      <tr key={line.roomTypeId}>
                        <td>{i + 1}</td>
                        <td>Loại {line.roomTypeName}</td>
                        <td>{money.format(line.revenue)}</td>
                        <td>{line.percentage}%</td>
                      </tr>
                    ))}
                    <tr>
                      <td colSpan={2}>
                        <strong>Tổng cộng</strong>
                      </td>
                      <td>
                        <strong>{money.format(current.totalRevenue)}</strong>
                      </td>
                      <td>
                        <strong>
                          {current.totalRevenue > 0 ? "100%" : "0%"}
                        </strong>
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          )}

          <div className="mt-6">
            <h3>Các kỳ báo cáo đã lưu</h3>
            <div className="tableWrap">
              <table>
                <thead>
                  <tr>
                    <th>Kỳ báo cáo</th>
                    <th>Tổng doanh thu tiền phòng</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {list.length === 0 ? (
                    <tr>
                      <td colSpan={3} className="text-center muted">
                        Chưa có báo cáo nào được lập.
                      </td>
                    </tr>
                  ) : (
                    list.map((r) => (
                      <tr key={r.id}>
                        <td>
                          <strong>
                            Tháng {String(r.month).padStart(2, "0")}/{r.year}
                          </strong>
                        </td>
                        <td>{money.format(r.totalRevenue)}</td>
                        <td>
                          <button
                            className="link"
                            onClick={() => openReport(r.id)}
                          >
                            <Icon name="print" />
                            Xem / In
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}
      {printing && (
        <ReportPrintModal report={printing} close={() => setPrinting(null)} />
      )}
    </section>
  );
}

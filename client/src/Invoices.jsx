import { useEffect, useRef, useState } from "react";
import { Check, Printer, ReceiptText, FileText, X } from "lucide-react";
import { request } from "./Access";
import { dateAt, dateLabel, money } from "./rooms";

function InvoicePrintModal({ invoice, close }) {
  const ref = useRef(null);
  useEffect(() => {
    const modal = ref.current;
    modal.showModal();
    return () => modal.close();
  }, []);

  const payDate = invoice.paymentDate.slice(0, 10);
  return (
    <dialog ref={ref} aria-labelledby="inv-print-title" onCancel={close}>
      <header className="panel-title">
        <div>
          <h2 id="inv-print-title">Hóa đơn thanh toán {invoice.code}</h2>
          <p>
            Ngày lập: {dateLabel(payDate)} · Người lập: {invoice.createdBy}
          </p>
        </div>
        <button className="icon" onClick={close} aria-label="Đóng">
          <X />
        </button>
      </header>
      <div className="panel-content">
        <dl className="summary">
          <dt>Khách hàng / Cơ quan</dt>
          <dd>{invoice.payerName}</dd>
          {invoice.payerAddress && (
            <>
              <dt>Địa chỉ</dt>
              <dd>{invoice.payerAddress}</dd>
            </>
          )}
          <dt>Ngày thanh toán</dt>
          <dd>{dateLabel(payDate)}</dd>
        </dl>

        <h3>Chi tiết tiền phòng (BM4)</h3>
        <div className="tableWrap">
          <table>
            <thead>
              <tr>
                <th>Phòng</th>
                <th>Số ngày</th>
                <th>Giá gốc</th>
                <th>Phụ thu</th>
                <th>Hệ số</th>
                <th>Đơn giá áp dụng</th>
                <th>Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              {invoice.lines.map((line) => (
                <tr key={line.stayId}>
                  <td>
                    {line.roomNumber} ({line.roomType})
                  </td>
                  <td>{line.days}</td>
                  <td>{money.format(line.basePrice)}</td>
                  <td>{Math.round(line.surchargeRate * 100)}%</td>
                  <td>×{line.maxGuestCoefficient}</td>
                  <td>{money.format(line.appliedUnitPrice)}</td>
                  <td>
                    <strong>{money.format(line.roomAmount)}</strong>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {invoice.services.length > 0 && (
          <>
            <h3>Chi tiết dịch vụ phát sinh</h3>
            <div className="tableWrap">
              <table>
                <thead>
                  <tr>
                    <th>Phiếu thuê</th>
                    <th>Dịch vụ</th>
                    <th>SL</th>
                    <th>Đơn giá</th>
                    <th>Thành tiền</th>
                  </tr>
                </thead>
                <tbody>
                  {invoice.services.map((s) => (
                    <tr key={s.id}>
                      <td>PT{s.stayId}</td>
                      <td>{s.serviceName}</td>
                      <td>
                        {s.quantity} {s.unit}
                      </td>
                      <td>{money.format(s.unitPrice)}</td>
                      <td>{money.format(s.amount)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}

        <dl className="summary">
          <dt>Tổng tiền phòng</dt>
          <dd>{money.format(invoice.roomTotal)}</dd>
          <dt>Tổng tiền dịch vụ</dt>
          <dd>{money.format(invoice.serviceTotal)}</dd>
          <dt>Tiền đặt cọc đã trừ</dt>
          <dd>-{money.format(invoice.depositTotal)}</dd>
          <dt>
            <strong>Tổng cộng thanh toán</strong>
          </dt>
          <dd>
            <strong>{money.format(invoice.total)}</strong>
          </dd>
        </dl>

        <footer>
          <button className="btn" onClick={() => window.print()}>
            <Printer />
            In hóa đơn (A4)
          </button>
          <button className="btn primary" onClick={close}>
            Hoàn tất
          </button>
        </footer>
      </div>
    </dialog>
  );
}

export function InvoicesView({ stays, initialStayId, onPaid }) {
  const [tab, setTab] = useState("checkout");
  const [selected, setSelected] = useState(() =>
    initialStayId ? [initialStayId] : [],
  );
  const [payerName, setPayerName] = useState("");
  const [payerAddress, setPayerAddress] = useState("");
  const [paymentDate, setPaymentDate] = useState(() => dateAt());
  const [preview, setPreview] = useState(null);
  const [history, setHistory] = useState([]);
  const [viewing, setViewing] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (initialStayId) {
      setSelected([initialStayId]);
      const st = stays.find((s) => s.id === initialStayId);
      if (st?.guest?.name && !payerName) setPayerName(st.guest.name);
      if (st?.guest?.address && !payerAddress)
        setPayerAddress(st.guest.address);
    }
  }, [initialStayId]);

  async function loadInvoices() {
    try {
      setHistory(await request("invoices"));
    } catch (e) {
      setError(e.message);
    }
  }

  useEffect(() => {
    if (tab === "list") loadInvoices();
  }, [tab]);

  function toggleStay(id) {
    setPreview(null);
    setError("");
    setSelected((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id],
    );
  }

  async function handlePreview(e) {
    e.preventDefault();
    if (selected.length === 0) {
      setError("Hãy chọn ít nhất một phòng đang thuê để xem trước hóa đơn.");
      return;
    }
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const calc = await request("invoices/preview", "POST", {
        stayIds: selected,
        paymentDate,
      });
      setPreview(calc);
      if (!payerName) {
        const first = stays.find((s) => s.id === selected[0]);
        if (first?.guest?.name) setPayerName(first.guest.name);
        if (first?.guest?.address) setPayerAddress(first.guest.address);
      }
    } catch (err) {
      setError(err.message);
      setPreview(null);
    } finally {
      setBusy(false);
    }
  }

  async function handleConfirm() {
    if (!preview) return;
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const created = await request("invoices", "POST", {
        stayIds: selected,
        payerName,
        payerAddress: payerAddress || null,
        paymentDate,
        expectedTotal: preview.netTotal,
      });
      setNotice(`Đã lập hóa đơn ${created.code} thành công.`);
      setPreview(null);
      setSelected([]);
      setPayerName("");
      setPayerAddress("");
      setViewing(created);
      await onPaid?.();
    } catch (err) {
      setError(err.message);
      if (err.status === 409) {
        setPreview(null);
        await onPaid?.();
      }
    } finally {
      setBusy(false);
    }
  }

  async function openInvoice(id) {
    setError("");
    try {
      setViewing(await request(`invoices/${id}`));
    } catch (err) {
      setError(err.message);
    }
  }

  return (
    <section>
      <div className="pageTitle">
        <div>
          <h1>Thanh toán & Hóa đơn (BM4)</h1>
          <p>
            Chọn một hoặc nhiều phòng đang thuê để xem trước tiền phòng, phụ
            thu, dịch vụ, cọc và chốt hóa đơn.
          </p>
        </div>
        <div className="switch">
          <button
            aria-pressed={tab === "checkout"}
            onClick={() => setTab("checkout")}
          >
            <ReceiptText />
            Lập hóa đơn (BM4)
          </button>
          <button aria-pressed={tab === "list"} onClick={() => setTab("list")}>
            <FileText />
            Hóa đơn đã lập
          </button>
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

      {tab === "checkout" && (
        <>
          <form onSubmit={handlePreview} className="panelCard" noValidate>
            <h3>1. Chọn các phòng cần thanh toán</h3>
            {stays.length === 0 ? (
              <p className="muted">Hiện không có phòng nào đang thuê.</p>
            ) : (
              <div className="tableWrap">
                <table>
                  <thead>
                    <tr>
                      <th>Chọn</th>
                      <th>Phiếu thuê</th>
                      <th>Phòng</th>
                      <th>Ngày nhận</th>
                      <th>Số khách</th>
                      <th>Đơn giá chốt</th>
                      <th>Tiền cọc</th>
                    </tr>
                  </thead>
                  <tbody>
                    {stays.map((st) => (
                      <tr key={st.id}>
                        <td>
                          <input
                            type="checkbox"
                            aria-label={`Chọn phòng ${st.number}`}
                            checked={selected.includes(st.id)}
                            onChange={() => toggleStay(st.id)}
                            style={{ width: 17, height: 17, minHeight: 0 }}
                          />
                        </td>
                        <td>PT{st.id}</td>
                        <td>
                          <strong>{st.number}</strong>
                        </td>
                        <td>{dateLabel(st.start)}</td>
                        <td>{st.count}</td>
                        <td>{money.format(st.price)}</td>
                        <td>{money.format(st.deposit ?? 0)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            <div className="fields mt-4">
              <label>
                Khách hàng / Cơ quan <span className="required">*</span>
                <input
                  aria-label="Khách hàng / Cơ quan"
                  maxLength={150}
                  required
                  value={payerName}
                  onChange={(e) => setPayerName(e.target.value)}
                />
              </label>
              <label>
                Địa chỉ
                <input
                  aria-label="Địa chỉ thanh toán"
                  maxLength={255}
                  value={payerAddress}
                  onChange={(e) => setPayerAddress(e.target.value)}
                />
              </label>
              <label>
                Ngày thanh toán <span className="required">*</span>
                <input
                  aria-label="Ngày thanh toán"
                  type="date"
                  required
                  value={paymentDate}
                  onChange={(e) => {
                    setPaymentDate(e.target.value);
                    setPreview(null);
                  }}
                />
              </label>
            </div>

            <div className="mt-4 flex justify-end">
              <button
                className="btn primary"
                disabled={busy || selected.length === 0}
              >
                {busy ? "Đang tính…" : "Xem trước hóa đơn"}
              </button>
            </div>
          </form>

          {preview && (
            <div className="panelCard">
              <h3>2. Bảng kê xem trước (BM4)</h3>
              <div className="tableWrap">
                <table>
                  <thead>
                    <tr>
                      <th>Phòng</th>
                      <th>Số ngày</th>
                      <th>Giá chốt</th>
                      <th>Phụ thu</th>
                      <th>Hệ số</th>
                      <th>Đơn giá áp dụng</th>
                      <th>Tiền phòng</th>
                      <th>Dịch vụ</th>
                      <th>Cọc</th>
                    </tr>
                  </thead>
                  <tbody>
                    {preview.lines.map((line) => (
                      <tr key={line.stayId}>
                        <td>
                          {line.roomNumber} (Loại {line.roomType})
                        </td>
                        <td>{line.days}</td>
                        <td>{money.format(line.basePrice)}</td>
                        <td>{Math.round(line.surchargeRate * 100)}%</td>
                        <td>×{line.maxGuestCoefficient}</td>
                        <td>{money.format(line.appliedUnitPrice)}</td>
                        <td>{money.format(line.roomAmount)}</td>
                        <td>{money.format(line.serviceAmount)}</td>
                        <td>{money.format(line.depositAmount)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <dl className="summary">
                <dt>Tổng tiền phòng</dt>
                <dd>{money.format(preview.totalRoomAmount)}</dd>
                <dt>Tổng tiền dịch vụ</dt>
                <dd>{money.format(preview.totalServiceAmount)}</dd>
                <dt>Tổng tiền đặt cọc</dt>
                <dd>-{money.format(preview.totalDepositAmount)}</dd>
                <dt>
                  <strong>Số tiền còn phải thu</strong>
                </dt>
                <dd>
                  <strong>{money.format(preview.netTotal)}</strong>
                </dd>
              </dl>

              {preview.refundDue > 0 && (
                <p role="alert" className="bannerError">
                  Tiền cọc vượt tổng chi phí {money.format(preview.refundDue)}.
                  Cần xử lý hoàn tiền trước khi chốt hóa đơn.
                </p>
              )}

              <div className="flex justify-end">
                <button
                  type="button"
                  className="btn primary"
                  disabled={busy || preview.refundDue > 0 || !payerName.trim()}
                  onClick={handleConfirm}
                >
                  <Check />
                  {busy ? "Đang chốt hóa đơn…" : "Xác nhận thanh toán"}
                </button>
              </div>
            </div>
          )}
        </>
      )}

      {tab === "list" && (
        <div className="tableWrap">
          <table>
            <thead>
              <tr>
                <th>Mã HĐ</th>
                <th>Ngày thanh toán</th>
                <th>Khách hàng / Cơ quan</th>
                <th>Phòng</th>
                <th>Tiền phòng</th>
                <th>Dịch vụ</th>
                <th>Cọc</th>
                <th>Trị giá</th>
                <th>Người lập</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {history.length === 0 ? (
                <tr>
                  <td colSpan={10} className="text-center muted">
                    Chưa có hóa đơn nào được lập.
                  </td>
                </tr>
              ) : (
                history.map((inv) => (
                  <tr key={inv.id}>
                    <td>
                      <strong>{inv.code}</strong>
                    </td>
                    <td>{dateLabel(inv.paymentDate.slice(0, 10))}</td>
                    <td>{inv.payerName}</td>
                    <td>{inv.roomNumbers.join(", ")}</td>
                    <td>{money.format(inv.roomTotal)}</td>
                    <td>{money.format(inv.serviceTotal)}</td>
                    <td>{money.format(inv.depositTotal)}</td>
                    <td>
                      <strong>{money.format(inv.total)}</strong>
                    </td>
                    <td>{inv.createdBy}</td>
                    <td>
                      <button
                        className="link"
                        onClick={() => openInvoice(inv.id)}
                      >
                        <Printer size={14} />
                        Xem / In lại
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {viewing && (
        <InvoicePrintModal invoice={viewing} close={() => setViewing(null)} />
      )}
    </section>
  );
}


import { PreviewUsage } from "./UsageList";
import { useEffect, useState } from "react";
import { useDialog } from "./useDialog";
import { createPortal } from "react-dom";
import { Icon } from "./Icon";
import { request } from "./Access";
import { dateAt, dateLabel, money } from "./rooms";

function InvoicePrintModal({ invoice, close }) {
  const ref = useDialog();

  const payDate = invoice.paymentDate.slice(0, 10);
  return createPortal(
    <dialog ref={ref} aria-labelledby="inv-print-title" onCancel={close}>
      <header className="panel-title">
        <div>
          <h2 id="inv-print-title">Hóa đơn thanh toán {invoice.code}</h2>
          <p>
            Ngày lập: {dateLabel(payDate)} · Người lập: {invoice.createdBy}
          </p>
        </div>
        <button className="icon" onClick={close} aria-label="Đóng">
          <Icon name="close" />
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

        <h3>Chi tiết tiền phòng</h3>
        <div className="tableWrap">
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Phòng</th>
                <th>Số ngày</th>
                <th>Giá gốc</th>
                <th>Tỷ lệ phụ thu</th>
                <th>Hệ số khách</th>
                <th>Tiền phụ thu</th>
                <th>Đơn giá áp dụng</th>
                <th>Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              {invoice.lines.map((line, i) => (
                <tr key={line.stayId}>
                  <td>{i + 1}</td>
                  <td>
                    {line.roomNumber} ({line.roomType})
                  </td>
                  <td>{line.days}</td>
                  <td>{money.format(line.basePrice)}</td>
                  <td>{Math.round(line.surchargeRate * 100)}%</td>
                  <td>×{line.maxGuestCoefficient}</td>
                  <td>{money.format(line.surchargeAmount)}</td>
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
                    <th>STT</th>
                    <th>Phiếu thuê</th>
                    <th>Dịch vụ</th>
                    <th>SL</th>
                    <th>Đơn giá</th>
                    <th>Thành tiền</th>
                  </tr>
                </thead>
                <tbody>
                  {invoice.services.map((s, i) => (
                    <tr key={s.id}>
                      <td>{i + 1}</td>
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
            <Icon name="print" />
            In hóa đơn (A4)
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

export function InvoicesView({ stays, initialStayId, onPaid, canUsage }) {
  const [tab, setTab] = useState("checkout");
  const [selected, setSelected] = useState(() =>
    initialStayId ? [initialStayId] : [],
  );
  const [organization, setOrganization] = useState(null);
  const [quote, setQuote] = useState(null);
  const paymentDate = dateAt();
  const rooms = stays.filter((s) => selected.includes(s.id));
  const first = rooms[0]?.guest;
  const mixed = rooms.some((s) => s.guest.customerId !== first.customerId);
  const individual = mixed ? null : first;
  const payerName = (organization ?? individual)?.name ?? "";
  const payerAddress = (organization ?? individual)?.address ?? "";
  const preview =
    quote &&
    quote.input.paymentDate === paymentDate &&
    quote.input.stayIds === selected &&
    rooms.length === selected.length &&
    quote.input.payerName === payerName.trim() &&
    quote.input.payerAddress === (payerAddress.trim() || null)
      ? quote.calc
      : null;
  const [history, setHistory] = useState([]);
  const [viewing, setViewing] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  function changePayer(next) {
    setOrganization(next);
    setQuote(null);
    setNotice("");
    setError("");
  }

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
    changePayer(null);
    setSelected((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id],
    );
  }

  async function handlePreview(e) {
    e?.preventDefault();
    if (busy || !selected.length) return;
    const input = {
      stayIds: selected,
      payerName: payerName.trim(),
      payerAddress: payerAddress.trim() || null,
      paymentDate: dateAt(),
      isOrganization: !!organization,
    };
    setBusy(true);
    setError("");
    setNotice("");
    setQuote(null);
    try {
      const calc = await request("invoices/preview", "POST", {
        stayIds: input.stayIds,
        paymentDate: input.paymentDate,
      });
      if (input.paymentDate !== dateAt()) {
        setError("Đã sang ngày mới. Vui lòng xem trước lại hóa đơn.");
      } else if (mixed && !organization) {
        setError(
          "Các phòng có khách khác nhau. Hãy lập riêng từng hóa đơn hoặc chọn cơ quan thanh toán chung.",
        );
      } else if (!input.payerName) {
        setError(
          organization
            ? "Nhập tên cơ quan thanh toán."
            : "Kiểm tra lại thông tin khách trong phiếu thuê.",
        );
      } else {
        setQuote({ input, calc });
      }
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleConfirm() {
    if (!preview || busy) return;
    if (quote.input.paymentDate !== dateAt()) {
      setQuote(null);
      setError("Đã sang ngày mới. Vui lòng xem trước lại hóa đơn.");
      return;
    }
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const created = await request("invoices", "POST", {
        ...quote.input,
        expectedTotal: preview.netTotal,
      });
      changePayer(null);
      setNotice(`Đã lập hóa đơn ${created.code} thành công.`);
      setSelected([]);
      setViewing(created);
      await onPaid?.();
    } catch (err) {
      setError(err.message);
      if (err.status === 409) {
        setQuote(null);
        setSelected([]);
        setOrganization(null);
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
          <h1>Thanh toán & Hóa đơn</h1>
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
            <Icon name="receipt_long" />
            Lập hóa đơn
          </button>
          <button
            aria-pressed={tab === "list"}
            disabled={busy}
            onClick={() => {
              setQuote(null);
              setError("");
              setTab("list");
            }}
          >
            <Icon name="description" />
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
                            disabled={busy}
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

            {selected.length > 0 && (
              <div className="mt-4">
                <label className="payerCheck">
                  <input
                    type="checkbox"
                    checked={!!organization}
                    disabled={busy}
                    style={{ width: 17, height: 17, minHeight: 0 }}
                    onChange={(e) =>
                      changePayer(
                        e.target.checked ? { name: "", address: "" } : null,
                      )
                    }
                  />
                  Cơ quan thanh toán
                  {mixed ? " chung cho các phòng đã chọn" : ""}
                </label>
                {organization && (
                  <div className="fields mt-4">
                    <label>
                      Tên cơ quan
                      <input
                        required
                        maxLength={150}
                        value={organization.name}
                        disabled={busy}
                        onChange={(e) =>
                          changePayer({ ...organization, name: e.target.value })
                        }
                      />
                    </label>
                    <label>
                      Địa chỉ cơ quan
                      <input
                        maxLength={255}
                        value={organization.address}
                        disabled={busy}
                        onChange={(e) =>
                          changePayer({
                            ...organization,
                            address: e.target.value,
                          })
                        }
                      />
                    </label>
                  </div>
                )}
              </div>
            )}
            <div className="fields mt-4">
              <label>
                Khách hàng / Cơ quan
                <input
                  aria-label="Khách hàng / Cơ quan"
                  readOnly
                  value={payerName}
                />
              </label>
              <label>
                Địa chỉ
                <input
                  aria-label="Địa chỉ thanh toán"
                  readOnly
                  value={payerAddress}
                />
              </label>
              <label>
                Ngày thanh toán
                <input
                  aria-label="Ngày thanh toán"
                  type="date"
                  readOnly
                  value={paymentDate}
                />
              </label>
            </div>

            <div className="mt-4 flex justify-end">
              <button
                className="btn primary"
                disabled={
                  busy ||
                  selected.length === 0 ||
                  rooms.length !== selected.length
                }
              >
                {busy ? "Đang tính…" : "Xem trước hóa đơn"}
              </button>
            </div>
          </form>

          {preview && (
            <div className="panelCard">
              <h3>2. Bảng kê xem trước</h3>
              <p>Tiền phòng đã bao gồm phụ thu.</p>
              <div className="tableWrap">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th>
                      <th>Phòng</th>
                      <th>Số ngày</th>
                      <th>Giá chốt</th>
                      <th>Tỷ lệ phụ thu</th>
                      <th>Hệ số khách</th>
                      <th>Tiền phụ thu</th>
                      <th>Đơn giá áp dụng</th>
                      <th>Tiền phòng</th>
                      <th>Dịch vụ</th>
                      <th>Cọc</th>
                    </tr>
                  </thead>
                  <tbody>
                    {preview.lines.map((line, i) => (
                      <tr key={line.stayId}>
                        <td>{i + 1}</td>
                        <td>
                          {line.roomNumber} (Loại {line.roomType})
                        </td>
                        <td>{line.days}</td>
                        <td>{money.format(line.basePrice)}</td>
                        <td>{Math.round(line.surchargeRate * 100)}%</td>
                        <td>×{line.maxGuestCoefficient}</td>
                        <td>{money.format(line.surchargeAmount)}</td>
                        <td>{money.format(line.appliedUnitPrice)}</td>
                        <td>{money.format(line.roomAmount)}</td>
                        <td>
                          {money.format(line.serviceAmount)}
                          {canUsage && line.serviceAmount > 0 && (
                            <PreviewUsage
                              stayId={line.stayId}
                              changed={() => handlePreview()}
                            />
                          )}
                        </td>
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
                  <Icon name="check" />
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
                        <Icon name="print" />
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

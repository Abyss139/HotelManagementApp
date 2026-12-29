import { UsageList } from "./UsageList";
import { createRoot } from "react-dom/client";
import { useCallback, useRef, useEffect, useState } from "react";
import { useDialog } from "./useDialog";
import { Icon } from "./Icon";
import {
  dateAt,
  dateLabel,
  emptyGuest,
  customerNumber,
  money,
  roomStatus,
  sampleSchedule,
} from "./rooms";
import { BookingForm, CheckInForm, Summary } from "./Forms";
import { Board, Status, roomImage, hide } from "./Board";
import { Access, Profile, request, SignIn } from "./Access";
import { RoomCatalog } from "./Catalog";
import { GuestsView } from "./Guests";
import { ExcelImportView } from "./ExcelImport";
import { ServicesView } from "./Services";
import { InvoicesView } from "./Invoices";
import { RulesView } from "./Rules";
import { ReportsView } from "./Reports";
import "./index.css";
import "./booking.css";

function Panel({ title, room, close, children }) {
  const ref = useDialog();
  useEffect(() => {
    ref.current.scrollTop = 0;
  }, [title]);
  return (
    <dialog ref={ref} aria-labelledby="panel-title" onCancel={close}>
      <header className="panel-title">
        <div>
          <h2 id="panel-title">{title}</h2>
          {room && (
            <p>
              Phòng {room.number} · Loại {room.type} ·{" "}
              {money.format(room.price)}/ngày
            </p>
          )}
        </div>
        <button className="icon" onClick={close} aria-label="Đóng">
          <Icon name="close" />
        </button>
      </header>
      <div className="panel-content">
        {room && (
          <div className="panelCover">
            <img
              src={roomImage(room.type, room.number)}
              alt=""
              onError={hide}
            />
          </div>
        )}
        {children}
      </div>
    </dialog>
  );
}

function StayReceipt({
  stay,
  close,
  demo,
  canUsage,
  canInvoice,
  onCheckout,
  onCancel,
}) {
  const [cancel, setCancel] = useState(false);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState("");
  async function cancelStay(event) {
    event.preventDefault();
    const reason = new FormData(event.currentTarget).get("reason").trim();
    setBusy(true);
    try {
      await request(`stays/${stay.id}/cancel`, "POST", { reason });
    } catch (e) {
      setProblem(e.message);
      setBusy(false);
      return;
    }
    onCancel();
  }
  const [usages, setUsages] = useState([]);
  const [catalog, setCatalog] = useState([]);
  const [serviceId, setServiceId] = useState("");
  const [qty, setQty] = useState(1);
  const [svcError, setSvcError] = useState("");
  const [svcBusy, setSvcBusy] = useState(false);

  useEffect(() => {
    if (demo || !canUsage || !stay?.id) return;
    let active = true;
    Promise.all([
      request(`stays/${stay.id}/services`).catch(() => []),
      request("services?activeOnly=true").catch(() => []),
    ]).then(([u, list]) => {
      if (!active) return;
      setUsages(u ?? []);
      setCatalog(list ?? []);
      if (list?.length) setServiceId(String(list[0].id));
    });
    return () => {
      active = false;
    };
  }, [demo, canUsage, stay?.id]);

  async function addService(e) {
    e.preventDefault();
    if (!serviceId) return;
    setSvcBusy(true);
    setSvcError("");
    try {
      const added = await request(`stays/${stay.id}/services`, "POST", {
        serviceId: Number(serviceId),
        quantity: Number(qty),
      });
      setUsages((prev) => [added, ...prev]);
      setQty(1);
    } catch (err) {
      setSvcError(err.message);
    } finally {
      setSvcBusy(false);
    }
  }

  const chosenSvc = catalog.find((s) => String(s.id) === String(serviceId));
  const svcSubtotal = usages.reduce((sum, u) => sum + u.amount, 0);

  return (
    <>
      <Status status="occupied" />
      <dl className="summary">
        <dt>Ngày bắt đầu thuê</dt>
        <dd>{dateLabel(stay.start)}</dd>
        <dt>Đơn giá đã chốt</dt>
        <dd>{money.format(stay.price)}</dd>
        {stay.reservation && (
          <>
            <dt>Phiếu đặt</dt>
            <dd>#{stay.reservation.id}</dd>
          </>
        )}
        {stay.deposit > 0 && (
          <>
            <dt>Tiền đặt cọc</dt>
            <dd>{money.format(stay.deposit)}</dd>
          </>
        )}
      </dl>
      <h3>Danh sách khách lưu trú</h3>
      {stay.guests.map((guest, i) => (
        <section key={guest.document} className="receipt">
          <strong>
            {i + 1}. {guest.name}
          </strong>{" "}
          · {guest.type}
          <p>CCCD / Hộ chiếu · {guest.document}</p>
          <p>Địa chỉ · {guest.address}</p>
        </section>
      ))}
      {!demo && canUsage && (
        <div className="mt-4 print:hidden">
          <h3>Dịch vụ phát sinh</h3>
          {svcError && (
            <p role="alert" className="bannerError">
              {svcError}
            </p>
          )}
          {catalog.length === 0 ? (
            <p className="muted">Chưa có dịch vụ nào đang cung cấp.</p>
          ) : (
            <form onSubmit={addService} className="fields mt-2">
              <label>
                Dịch vụ
                <select
                  aria-label="Chọn dịch vụ"
                  value={serviceId}
                  onChange={(e) => setServiceId(e.target.value)}
                >
                  {catalog.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.name} ({money.format(s.price)}/{s.unit})
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Số lượng
                <input
                  aria-label="Số lượng dịch vụ"
                  type="number"
                  min="1"
                  value={qty}
                  onChange={(e) => setQty(e.target.value)}
                />
              </label>
              <div className="col-span-2 flex items-center justify-between">
                <small className="muted">
                  Tạm tính:{" "}
                  <strong>
                    {chosenSvc
                      ? money.format(chosenSvc.price * Math.max(1, Number(qty)))
                      : "0 ₫"}
                  </strong>
                </small>
                <button className="btn" disabled={svcBusy}>
                  {svcBusy ? "Đang ghi…" : "Ghi dịch vụ"}
                </button>
              </div>
            </form>
          )}
          {usages.length > 0 && (
            <div className="mt-2">
              <UsageList
                rows={usages}
                catalog={catalog}
                changed={async () =>
                  setUsages(await request("stays/" + stay.id + "/services"))
                }
              />
              <p className="mt-2 text-right">
                Tổng dịch vụ: <strong>{money.format(svcSubtotal)}</strong>
              </p>
            </div>
          )}
        </div>
      )}
      {onCancel &&
        (cancel ? (
          <form
            className="grid gap-3 rounded-lg border border-red-200 bg-red-50 p-4 print:hidden"
            onSubmit={cancelStay}
          >
            <strong>
              Xóa phiếu thuê PT{stay.id} của phòng {stay.number}?
            </strong>
            <p>
              Thao tác này xóa phiếu và danh sách lưu trú trên phiếu.
              {stay.reservation &&
                " Phiếu đặt sẽ trở về trạng thái chưa nhận phòng."}
            </p>
            <label>
              Lý do hủy
              <input required name="reason" maxLength={80} />
            </label>
            {problem && (
              <p role="alert" className="error">
                {problem}
              </p>
            )}
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                className="btn"
                disabled={busy}
                onClick={() => {
                  setCancel(false);
                  setProblem("");
                }}
              >
                Giữ phiếu
              </button>
              <button type="submit" className="btn" disabled={busy}>
                Xác nhận hủy phiếu
              </button>
            </div>
          </form>
        ) : (
          <button className="btn print:hidden" onClick={() => setCancel(true)}>
            Hủy phiếu lập nhầm
          </button>
        ))}
      <footer>
        <button className="btn" onClick={() => window.print()}>
          <Icon name="print" />
          In phiếu
        </button>
        {!demo && canInvoice && (
          <button
            className="btn"
            onClick={() => {
              close();
              onCheckout?.(stay.id);
            }}
          >
            <Icon name="receipt_long" />
            Thanh toán
          </button>
        )}
        <button className="btn primary" onClick={close}>
          Hoàn tất
        </button>
      </footer>
    </>
  );
}

function mapReservation(r) {
  return {
    id: r.id,
    roomId: r.roomId,
    number: r.number,
    customerId: r.customerCode,
    guest: {
      name: r.guest.name,
      document: r.guest.document,
      phone: r.guest.phone,
      address: r.guest.address ?? "",
      type: r.guest.guestTypeName,
      guestTypeId: r.guest.guestTypeId,
      customerId: r.customerCode,
    },
    count: r.count,
    start: r.start,
    end: r.end,
    created: r.created,
    deposit: r.deposit,
    note: r.note ?? "",
    checkedIn: false,
    received: r.status === "Đã nhận",
    status: r.status,
  };
}

function mapStay(s) {
  const guests = (s.guests ?? []).map((g) => ({
    name: g.name,
    document: g.document,
    phone: g.phone,
    address: g.address ?? "",
    type: g.type,
    guestTypeId: g.guestTypeId,
    customerId: g.code,
  }));
  return {
    id: s.id,
    roomId: s.roomId,
    number: s.number,
    guest: guests[0] ?? emptyGuest,
    guests,
    count: guests.length,
    start: s.start,
    end: s.end ?? "",
    price: s.price,
    deposit: s.deposit ?? 0,
    checkedIn: true,
    reservation: s.reservationId ? { id: s.reservationId } : null,
  };
}

function Desk({ rooms, reloadRooms, user, onSession, change }) {
  const can = (code) => user.permissions.includes(code);
  const showAdmin = can("access") || can("audit");
  const [schedule, setSchedule] = useState(() =>
    user.demo ? sampleSchedule(rooms) : [],
  );
  const [allReservations, setAllReservations] = useState([]);
  const [activeStays, setActiveStays] = useState([]);
  const [checkoutStayId, setCheckoutStayId] = useState(null);
  const [guestTypes, setGuestTypes] = useState([]);
  const [view, setView] = useState(
    can("rooms") ? "rooms" : showAdmin ? "access" : "none",
  );
  const [panel, setPanel] = useState(null);

  const [today, setToday] = useState(() => dateAt());
  useEffect(() => {
    const timer = setInterval(() => setToday(dateAt()), 30000);
    return () => clearInterval(timer);
  }, []);

  const [maxGuests, setMaxGuests] = useState(user.demo ? 3 : null);
  const [deskError, setDeskError] = useState("");
  const revision = useRef(0);
  const refreshDesk = useCallback(async () => {
    if (user.demo) return;
    const seq = ++revision.current;
    const desk = can("stays") || can("bookings");
    try {
      const [, resList, stayList, types, limit] = await Promise.all([
        can("rooms") && reloadRooms(() => seq === revision.current),
        can("bookings") ? request("reservations") : [],
        can("stays") ? request("stays") : [],
        desk && can("rooms") ? request("guests/types") : [],
        desk && can("rooms") ? request("rooms/guest-limit") : null,
      ]);
      if (seq !== revision.current) return;
      const mappedRes = resList.map(mapReservation);
      const mappedStays = stayList.map(mapStay);
      setMaxGuests(limit);
      setGuestTypes(types);
      setAllReservations(mappedRes);
      setActiveStays(mappedStays);
      setSchedule([
        ...mappedRes.filter((r) => r.status === "Chưa nhận phòng"),
        ...mappedStays,
      ]);
      setDeskError("");
    } catch {
      if (seq === revision.current)
        setDeskError(
          "Không thể cập nhật lịch phòng và quy định. Vui lòng tải lại trước khi tiếp tục.",
        );
    }
  }, [user, reloadRooms]);

  useEffect(() => {
    refreshDesk();
    return () => {
      revision.current++;
    };
  }, [refreshDesk, today]);

  const [cleaningBusy, setCleaningBusy] = useState(false);
  const [cleaningError, setCleaningError] = useState("");
  const overdue = rooms.filter(
    (r) => r.now === "cleaning" && r.cleaningOverdue,
  );
  useEffect(() => {
    if (user.demo || !user.permissions.includes("rooms") || view !== "rooms")
      return;
    let active = true;
    let pending = false;
    async function syncRooms() {
      if (pending || document.hidden) return;
      const seq = revision.current;
      pending = true;
      try {
        await reloadRooms(() => active && seq === revision.current);
      } catch {
        if (active && seq === revision.current)
          setDeskError("Không cập nhật được trạng thái phòng. Hãy tải lại.");
      } finally {
        pending = false;
      }
    }
    syncRooms();
    const timer = setInterval(syncRooms, 30000);
    document.addEventListener("visibilitychange", syncRooms);
    return () => {
      active = false;
      clearInterval(timer);
      document.removeEventListener("visibilitychange", syncRooms);
    };
  }, [user, view, reloadRooms]);

  async function finishCleaning(target) {
    setCleaningBusy(true);
    setCleaningError("");
    try {
      await request("rooms/" + target.id + "/finish-cleaning", "POST", {
        startedAt: target.cleaningStartedAt,
      });
      setPanel((current) => (current?.room === target ? null : current));
    } catch (e) {
      setCleaningError(e.message);
    } finally {
      await refreshDesk();
      setCleaningBusy(false);
    }
  }

  function openRoom(room, range) {
    setCleaningError("");
    refreshDesk();
    setPanel({ room, range, step: "room" });
  }
  function showBooking(booking) {
    setPanel({
      room: rooms.find((r) => r.number === booking.number),
      step: "detail",
      booking,
    });
  }
  const room = panel?.room;
  const booking = panel?.booking;
  function close() {
    setPanel(null);
  }
  function back() {
    setPanel({ ...panel, step: booking ? "detail" : "room" });
  }

  async function save(draft) {
    if (user.demo) {
      const id = draft.id ?? schedule.length + 1;
      const customerId = customerNumber(draft.guest, schedule);
      const record = {
        ...draft,
        id,
        customerId,
        guest: { ...draft.guest, customerId },
        created: draft.created ?? today,
      };
      setSchedule(
        draft.id
          ? schedule.map((item) => (item.id === draft.id ? record : item))
          : [...schedule, record],
      );
      showBooking(record);
      return;
    }

    if (draft.checkedIn) {
      const targetRoom =
        rooms.find((r) => r.number === draft.number) ?? panel?.room;
      const payload = {
        roomId: draft.roomId ?? targetRoom.id,
        start: draft.start,
        end: draft.end || null,
        reservationId: draft.reservation?.id ?? null,
        guests: draft.guests.map((g) => {
          const matchedType = guestTypes.find((t) => t.name === g.type);
          return {
            name: g.name,
            guestTypeId: g.guestTypeId ?? matchedType?.id ?? null,
            document: g.document,
            phone: g.phone,
            address: g.address,
          };
        }),
      };
      const created = await request("stays", "POST", payload);
      await refreshDesk();
      showBooking(mapStay(created));
    } else {
      const targetRoom =
        rooms.find((r) => r.number === draft.number) ?? panel?.room;
      const payload = {
        roomId: draft.roomId ?? targetRoom.id,
        start: draft.start,
        end: draft.end,
        count: Number(draft.count),
        deposit: Number(draft.deposit),
        note: draft.note || null,
        guest: {
          name: draft.guest.name,
          document: draft.guest.document,
          phone: draft.guest.phone,
          guestTypeId: draft.guest.guestTypeId ?? null,
          address: draft.guest.address || null,
        },
      };
      const saved = draft.id
        ? await request(`reservations/${draft.id}`, "PUT", payload)
        : await request("reservations", "POST", payload);
      await refreshDesk();
      showBooking(mapReservation(saved));
    }
  }

  const initial = booking ?? {
    ...panel?.range,
    number: room?.number,
    roomId: room?.id,
    count: 1,
    guest: emptyGuest,
    deposit: 0,
    note: "",
    checkedIn: false,
  };
  const details = room
    ? schedule
        .filter(
          (r) =>
            r.number === room.number &&
            (r.checkedIn || !r.end || r.end > today),
        )
        .sort((a, b) => a.start.localeCompare(b.start))
    : [];
  const roomToday = user.demo
    ? room && roomStatus(room, schedule, today, dateAt(1))
    : (rooms.find((r) => r.id === room?.id)?.now ?? room?.now);
  const titles = {
    room: "Chi tiết phòng",
    book: booking ? "Sửa phiếu đặt" : "Đặt phòng",
    checkin: "Nhận phòng",
    detail: booking?.checkedIn
      ? "Phiếu thuê PT" + booking.id
      : "Phiếu đặt #" + booking?.id,
  };
  const reservations = user.demo
    ? schedule
        .flatMap((item) =>
          item.checkedIn
            ? item.reservation
              ? [{ ...item.reservation, received: true }]
              : []
            : [item],
        )
        .sort((a, b) => b.id - a.id)
    : allReservations;

  return (
    <>
      <header className="masthead">
        <div className="wrap topbar">
          <div className="brand">
            <Icon name="apartment" />
            Hotel Desk
          </div>
          <nav>
            {can("rooms") && (
              <button
                aria-current={view === "rooms" ? "page" : undefined}
                onClick={() => setView("rooms")}
              >
                <Icon name="grid_view" filled={view === "rooms"} />
                Sơ đồ phòng
              </button>
            )}
            {can("bookings") && can("rooms") && (
              <button
                aria-current={view === "bookings" ? "page" : undefined}
                onClick={() => setView("bookings")}
              >
                <Icon name="event_available" filled={view === "bookings"} />
                Phiếu đặt
              </button>
            )}
            {!user.demo && can("guests") && (
              <button
                aria-current={view === "guests" ? "page" : undefined}
                onClick={() => setView("guests")}
              >
                <Icon name="group" filled={view === "guests"} />
                Khách hàng
              </button>
            )}
            {!user.demo && can("catalog") && (
              <button
                aria-current={view === "catalog" ? "page" : undefined}
                onClick={() => setView("catalog")}
              >
                <Icon name="bed" filled={view === "catalog"} />
                Danh mục phòng
              </button>
            )}
            {!user.demo && can("invoices") && (
              <button
                aria-current={view === "invoices" ? "page" : undefined}
                onClick={() => {
                  setCheckoutStayId(null);
                  setView("invoices");
                }}
              >
                <Icon name="receipt_long" filled={view === "invoices"} />
                Hóa đơn
              </button>
            )}
            {!user.demo && can("reports") && (
              <button
                aria-current={view === "reports" ? "page" : undefined}
                onClick={() => setView("reports")}
              >
                <Icon name="bar_chart" filled={view === "reports"} />
                Báo cáo
              </button>
            )}
            {!user.demo && can("services") && (
              <button
                aria-current={view === "services" ? "page" : undefined}
                onClick={() => setView("services")}
              >
                <Icon name="room_service" filled={view === "services"} />
                Dịch vụ
              </button>
            )}
            {!user.demo && can("rules") && (
              <button
                aria-current={view === "rules" ? "page" : undefined}
                onClick={() => setView("rules")}
              >
                <Icon name="book_2" filled={view === "rules"} />
                Quy định
              </button>
            )}
            {!user.demo && can("import") && (
              <button
                aria-current={view === "import" ? "page" : undefined}
                onClick={() => setView("import")}
              >
                <Icon name="table_view" filled={view === "import"} />
                Nhập Excel
              </button>
            )}
            {showAdmin && (
              <button
                aria-current={view === "access" ? "page" : undefined}
                onClick={() => setView("access")}
              >
                <Icon name="admin_panel_settings" filled={view === "access"} />
                Quản trị
              </button>
            )}
          </nav>
          {!user.demo ? (
            <Profile user={user} onSession={onSession} change={change} />
          ) : (
            <div className="profile">
              <span>LT</span>
              <div>
                Lễ tân<small>Dữ liệu mẫu</small>
              </div>
            </div>
          )}
        </div>
      </header>
      <main className="wrap">
        {deskError && (
          <p role="alert" className="bannerError">
            {deskError}{" "}
            <button className="underline" onClick={refreshDesk}>
              Thử lại
            </button>
          </p>
        )}
        {view === "access" && showAdmin && (
          <Access
            user={user}
            refresh={async () => onSession(await request("session"))}
          />
        )}
        {view === "catalog" && !user.demo && can("catalog") && (
          <RoomCatalog onSaved={refreshDesk} />
        )}
        {view === "guests" && !user.demo && can("guests") && <GuestsView />}
        {view === "services" && !user.demo && can("services") && (
          <ServicesView />
        )}
        {view === "invoices" && !user.demo && can("invoices") && (
          <InvoicesView
            stays={activeStays}
            canUsage={can("usage")}
            initialStayId={checkoutStayId}
            onPaid={refreshDesk}
          />
        )}
        {view === "reports" && !user.demo && can("reports") && <ReportsView />}
        {view === "rules" && !user.demo && can("rules") && (
          <RulesView onChanged={refreshDesk} />
        )}
        {view === "import" && !user.demo && can("import") && (
          <ExcelImportView onImported={refreshDesk} />
        )}
        {view === "none" && (
          <p className="py-8">Vai trò này chưa có màn hình được cấp quyền.</p>
        )}
        {can("rooms") && (
          <div hidden={view !== "rooms"}>
            {overdue.length > 0 && (
              <p role="status" className="panelCard mb-3">
                <strong>Đã đến giờ kiểm tra phòng</strong> · Đang dọn từ 60 phút
                trở lên:{" "}
                {overdue.map((r) => (
                  <button
                    key={r.id}
                    className="btn"
                    onClick={() =>
                      openRoom(r, { start: today, end: dateAt(1) })
                    }
                  >
                    Phòng {r.number}
                  </button>
                ))}
              </p>
            )}
            <Board
              demo={user.demo}
              rooms={rooms}
              today={today}
              schedule={schedule}
              openRoom={openRoom}
            />
          </div>
        )}
        {view === "bookings" && (
          <>
            <div className="pageTitle">
              <h1>Phiếu đặt phòng</h1>
              <button className="btn primary" onClick={() => setView("rooms")}>
                <Icon name="add" />
                Chọn phòng
              </button>
            </div>
            <div className="tableWrap">
              <table>
                <thead>
                  <tr>
                    {[
                      "STT",
                      "Mã phiếu",
                      "Người đặt",
                      "Phòng",
                      "Số khách",
                      "Ngày nhận",
                      "Ngày trả",
                      "Ngày lập",
                      "Ghi chú",
                      "Tiền cọc",
                      "Trạng thái",
                      "",
                    ].map((label) => (
                      <th key={label}>{label}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {reservations.map((entry, i) => (
                    <tr key={entry.id}>
                      <td>{i + 1}</td>
                      <td>#{entry.id}</td>
                      <td>{entry.guest.name}</td>
                      <td>{entry.number}</td>
                      <td>{entry.count}</td>
                      <td>{dateLabel(entry.start)}</td>
                      <td>{dateLabel(entry.end)}</td>
                      <td>{dateLabel(entry.created)}</td>
                      <td className="note">{entry.note || "—"}</td>
                      <td>{money.format(entry.deposit)}</td>
                      <td>
                        {entry.received
                          ? "Đã nhận"
                          : entry.status || "Chưa nhận phòng"}
                      </td>
                      <td>
                        <button
                          className="link"
                          onClick={() => showBooking(entry)}
                        >
                          Xem phiếu <Icon name="chevron_right" />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </main>
      {panel && (
        <Panel
          title={titles[panel.step]}
          room={panel.step === "book" && booking ? null : room}
          close={close}
        >
          {panel.step === "room" && (
            <>
              <div className="flex items-center justify-between">
                <strong>Hôm nay · {dateLabel(today)}</strong>
                <Status status={roomToday} />
              </div>
              {cleaningError && (
                <p role="alert" className="error">
                  {cleaningError}
                </p>
              )}
              {roomToday === "cleaning" && !user.demo && (
                <div className="my-3">
                  <p className="muted">
                    {overdue.some((r) => r.id === room.id)
                      ? "Đã qua 60 phút. Vui lòng kiểm tra phòng trước khi nhận khách."
                      : "Chỉ mở phòng cho khách mới khi đã dọn xong."}
                  </p>
                  {can("stays") && (
                    <button
                      className="btn primary"
                      disabled={cleaningBusy}
                      onClick={() => finishCleaning(room)}
                    >
                      {cleaningBusy ? "Đang xác nhận…" : "Xác nhận đã dọn xong"}
                    </button>
                  )}
                </div>
              )}
              <h3>Lịch phòng</h3>
              {!can("bookings") && !can("stays") ? (
                <p className="muted">
                  Vai trò này chỉ được xem tình trạng phòng.
                </p>
              ) : deskError || !maxGuests ? (
                <p className="muted">{deskError || "Đang tải lịch phòng…"}</p>
              ) : details.length === 0 ? (
                <p className="muted">Chưa có lượt đặt hoặc thuê phòng.</p>
              ) : (
                details
                  .filter((e) => can(e.checkedIn ? "stays" : "bookings"))
                  .map((entry) => (
                    <button
                      key={`${entry.checkedIn ? "s" : "b"}-${entry.id}`}
                      className="record"
                      onClick={() => showBooking(entry)}
                    >
                      <Icon name="calendar_month" />
                      <span>
                        {entry.guest.name}
                        <small>
                          {dateLabel(entry.start)} –{" "}
                          {entry.end ? dateLabel(entry.end) : "Chưa trả"}
                        </small>
                      </span>
                      <span>{entry.checkedIn ? "Đang thuê" : "Đã đặt"}</span>
                      <Icon name="chevron_right" />
                    </button>
                  ))
              )}
              <footer>
                {can("bookings") && !!maxGuests && !deskError && (
                  <button
                    className="btn"
                    onClick={() => setPanel({ ...panel, step: "book" })}
                  >
                    <Icon name="calendar_month" />
                    Đặt phòng
                  </button>
                )}
                {can("stays") &&
                  !!maxGuests &&
                  !deskError &&
                  roomToday === "available" &&
                  initial.start === today && (
                    <button
                      className="btn primary"
                      onClick={() => setPanel({ ...panel, step: "checkin" })}
                    >
                      <Icon name="key" />
                      Nhận phòng
                    </button>
                  )}
              </footer>
            </>
          )}
          {panel.step === "book" && (
            <BookingForm
              maxGuests={maxGuests}
              guestTypes={guestTypes}
              {...{
                initial,
                rooms,
                schedule,
                save,
                back,
                demo: !!user.demo,
                onConflict: refreshDesk,
              }}
            />
          )}
          {panel.step === "checkin" && (
            <CheckInForm
              maxGuests={maxGuests}
              {...{
                initial,
                room,
                rooms,
                schedule,
                save,
                back,
                demo: !!user.demo,
                guestTypes,
                onConflict: refreshDesk,
              }}
            />
          )}
          {panel.step === "detail" && (
            <>
              {booking.checkedIn ? (
                <StayReceipt
                  stay={booking}
                  close={close}
                  demo={!!user.demo}
                  onCancel={
                    !user.demo && can("cancel_stay") && can("stays")
                      ? () => {
                          close();
                          refreshDesk().catch(() => window.location.reload());
                        }
                      : null
                  }
                  canUsage={can("usage")}
                  canInvoice={can("invoices")}
                  onCheckout={(stayId) => {
                    setCheckoutStayId(stayId);
                    setView("invoices");
                  }}
                />
              ) : (
                <>
                  <strong>
                    {booking.received
                      ? "Đã nhận"
                      : booking.status || "Chưa nhận phòng"}
                  </strong>
                  <Summary booking={booking} />
                </>
              )}
              {!deskError &&
                !!maxGuests &&
                !booking.checkedIn &&
                !booking.received &&
                booking.start >= today && (
                  <footer>
                    {can("bookings") && (
                      <button
                        className="btn"
                        onClick={() => setPanel({ ...panel, step: "book" })}
                      >
                        <Icon name="edit" />
                        Sửa phiếu
                      </button>
                    )}
                    {can("stays") && booking.start === today && (
                      <button
                        className="btn primary"
                        onClick={() => setPanel({ ...panel, step: "checkin" })}
                      >
                        <Icon name="key" />
                        Nhận phòng
                      </button>
                    )}
                  </footer>
                )}
            </>
          )}
        </Panel>
      )}
    </>
  );
}

const demo = { demo: true, permissions: ["rooms", "bookings", "stays"] };
async function loadUser(setSeeded) {
  if (import.meta.env.MODE === "mock") return demo;
  const health = await request("health");
  if (health.database === "disabled") return demo;
  setSeeded(health.mode === "demo");
  document.title =
    health.mode === "demo" ? "Hotel Desk" : "Hotel Desk · Production";
  return request("session");
}

function App() {
  const [seeded, setSeeded] = useState(false);
  const [user, setUser] = useState(undefined);
  const [rooms, setRooms] = useState(null);
  const [failed, setFailed] = useState(false);
  const [change, setChange] = useState(false);
  function update(next) {
    setChange(false);
    setUser(next);
  }
  useEffect(() => {
    function end() {
      update(null);
    }
    window.addEventListener("session-ended", end);
    loadUser(setSeeded)
      .then(update)
      .catch((e) => {
        if (e.status !== 401) setFailed(true);
      });
    return () => window.removeEventListener("session-ended", end);
  }, []);
  const load = !!user?.permissions.includes("rooms");
  const reloadRooms = useCallback(async (isCurrent) => {
    const r = await request("rooms");
    if (isCurrent()) setRooms(r);
  }, []);
  useEffect(() => {
    if (!load) return;
    let active = true;
    request("rooms")
      .then((r) => {
        if (active) setRooms(r);
      })
      .catch((e) => {
        if (active && e.status !== 401) setFailed(true);
      });
    return () => {
      active = false;
    };
  }, [load]);
  if (failed)
    return (
      <p role="alert" className="p-8 text-center">
        Không thể kết nối hệ thống.{" "}
        <button className="underline" onClick={() => location.reload()}>
          Thử lại
        </button>
      </p>
    );
  if (user === undefined || (load && rooms === null))
    return <p className="p-8 text-center">Đang tải…</p>;
  if (!user || change || user.mustChange || (!user.demo && !user.role))
    return (
      <SignIn
        seeded={seeded}
        user={user}
        onSession={update}
        cancel={change ? () => setChange(false) : null}
      />
    );
  return (
    <Desk
      key={user.role + "-" + user.permissions.join(",")}
      rooms={rooms ?? []}
      reloadRooms={reloadRooms}
      user={user}
      onSession={update}
      change={() => setChange(true)}
    />
  );
}
createRoot(document.getElementById("root")).render(<App />);

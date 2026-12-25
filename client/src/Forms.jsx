import { useEffect, useLayoutEffect, useRef, useState } from "react";
import { Icon } from "./Icon";
import { request } from "./Access";
import {
  dateAt,
  dateLabel,
  demoGuests,
  emptyGuest,
  guestErrors,
  money,
  validateGuests,
  validatePeriod,
} from "./rooms";

function Field({ label, error, ...props }) {
  return (
    <label>
      {label}
      {props.required && <span className="required"> *</span>}
      <input {...props} aria-invalid={!!error} />
      {error && <small className="error">{error}</small>}
    </label>
  );
}

function useValidationFocus(errors) {
  const submittedForm = useRef(null);
  // Focus once after the validation messages render, before the next user input.
  useLayoutEffect(() => {
    const form = submittedForm.current;
    submittedForm.current = null;
    form?.querySelector('[aria-invalid="true"]')?.focus();
  }, [errors]);

  return (form) => {
    submittedForm.current = form;
  };
}

function GuestLookup({ index, select, demo = true }) {
  const [query, setQuery] = useState("");
  const [remote, setRemote] = useState([]);
  const keyword = query.trim().toLowerCase();

  useEffect(() => {
    if (demo || !keyword) {
      setRemote([]);
      return;
    }
    setRemote([]);
    let active = true;
    const timer = setTimeout(() => {
      request("guests?pageSize=6&q=" + encodeURIComponent(query.trim()))
        .then((res) => {
          if (!active) return;
          setRemote(
            (res?.items ?? []).map((g) => ({
              name: g.name,
              document: g.document,
              phone: g.phone,
              address: g.address ?? "",
              type: g.guestTypeName,
              guestTypeId: g.guestTypeId,
              customerId: g.code,
            })),
          );
        })
        .catch(() => {
          if (active) setRemote([]);
        });
    }, 150);
    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [demo, keyword, query]);

  const results = demo
    ? demoGuests.filter((person) =>
        [person.name, person.document, person.phone].some((value) =>
          value.toLowerCase().includes(keyword),
        ),
      )
    : remote;

  return (
    <div className="lookup">
      <input
        type="search"
        placeholder="Tìm tên, CCCD, SĐT"
        aria-label={"Tìm khách " + (index + 1)}
        value={query}
        onChange={(e) => setQuery(e.target.value)}
      />
      {keyword && (
        <div>
          {results.map((person) => (
            <button
              type="button"
              key={person.document}
              onClick={() => {
                select(person);
                setQuery("");
              }}
            >
              {person.name} · {person.document}
            </button>
          ))}
          {!results.length && (
            <small>Chưa có hồ sơ phù hợp. Nhập mới bên dưới.</small>
          )}
        </div>
      )}
    </div>
  );
}

function GuestFields({
  guest,
  change,
  errors = {},
  stay = false,
  guestTypes = [],
}) {
  const bind = (key) => ({
    value: guest[key] ?? "",
    onChange: (event) => change({ ...guest, [key]: event.target.value }),
    error: errors[key],
    required: true,
  });
  const activeTypes = guestTypes.length
    ? guestTypes.filter((t) => t.status === "Đang nhận")
    : [
        { id: 1, name: "Nội địa" },
        { id: 2, name: "Nước ngoài" },
      ];
  return (
    <div className="fields">
      <Field label="Họ tên" maxLength={100} {...bind("name")} />
      <Field
        label="Số điện thoại"
        type="tel"
        maxLength={15}
        {...bind("phone")}
      />

      {(stay || guestTypes.length > 0) && (
        <label>
          Loại khách {stay && <span className="required">*</span>}
          <select
            value={!stay && !guest.guestTypeId ? "" : guest.type}
            onChange={(event) => {
              const name = event.target.value;
              const match = activeTypes.find((t) => t.name === name);
              change({ ...guest, type: name, guestTypeId: match?.id ?? null });
            }}
          >
            {!stay && (
              <option value="">Theo hồ sơ · Khách mới mặc định nội địa</option>
            )}
            {(stay || guest.guestTypeId != null) &&
              !activeTypes.some((t) => t.name === guest.type) && (
                <option disabled value={guest.type}>
                  Chọn loại khách đang nhận
                </option>
              )}
            {activeTypes.map((t) => (
              <option key={t.id} value={t.name}>
                {t.name}
              </option>
            ))}
          </select>
          {errors.type && <small className="error">{errors.type}</small>}
        </label>
      )}
      <Field
        className={stay ? "" : "wide"}
        label="CCCD / Hộ chiếu"
        maxLength={20}
        {...bind("document")}
      />
      {stay && <Field label="Địa chỉ" maxLength={255} {...bind("address")} />}
    </div>
  );
}

function Period({ draft, setDraft, error, stay = false }) {
  return (
    <>
      <div className="fields">
        <Field
          label={stay ? "Ngày bắt đầu thuê" : "Ngày nhận"}
          type="date"
          min={stay ? undefined : dateAt()}
          max={stay ? dateAt() : undefined}
          value={draft.start}
          required
          onChange={(e) => setDraft({ ...draft, start: e.target.value })}
        />
        <Field
          label="Ngày trả dự kiến"
          type="date"
          min={draft.start}
          value={draft.end}
          required={!stay}
          error={error}
          onChange={(e) => setDraft({ ...draft, end: e.target.value })}
        />
      </div>
    </>
  );
}

export function Summary({ booking }) {
  return (
    <dl className="summary">
      {booking.id && (
        <>
          <dt>Ngày lập</dt>
          <dd>{dateLabel(booking.created)}</dd>
          <dt>Mã khách hàng</dt>
          <dd>{booking.customerId}</dd>
        </>
      )}
      <dt>Phòng</dt>
      <dd>{booking.number}</dd>
      <dt>Người đặt</dt>
      <dd>{booking.guest.name}</dd>
      <dt>Điện thoại</dt>
      <dd>{booking.guest.phone}</dd>
      <dt>CCCD / Hộ chiếu</dt>
      <dd>{booking.guest.document}</dd>
      <dt>Nhận phòng</dt>
      <dd>{dateLabel(booking.start)}</dd>
      <dt>Trả dự kiến</dt>
      <dd>{dateLabel(booking.end)}</dd>
      <dt>Số khách</dt>
      <dd>{booking.count}</dd>
      <dt>Đặt cọc</dt>
      <dd>{money.format(booking.deposit)}</dd>
      {booking.note && (
        <>
          <dt>Ghi chú</dt>
          <dd>{booking.note}</dd>
        </>
      )}
    </dl>
  );
}

export function BookingForm({
  initial,
  maxGuests,
  guestTypes = [],
  schedule,
  rooms,
  save,
  back,
  demo = true,
  onConflict,
}) {
  const [draft, setDraft] = useState(initial);
  const [errors, setErrors] = useState({});
  const showErrors = useValidationFocus(errors);
  const [review, setReview] = useState(false);
  const [serverError, setServerError] = useState("");
  const [conflict, setConflict] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(e) {
    e.preventDefault();
    setServerError("");
    const next = guestErrors(draft.guest);
    const selected = rooms.find((r) => r.number === draft.number);
    const period = validatePeriod(draft, schedule, selected);
    if (period) next.period = period;
    const count = Number(draft.count);
    const deposit = Number(draft.deposit);
    if (!Number.isInteger(count) || count < 1 || count > maxGuests)
      next.count = "Mỗi phòng từ 1 đến " + maxGuests + " khách.";
    if (!Number.isSafeInteger(deposit) || deposit < 0)
      next.deposit = "Tiền cọc phải là số nguyên không âm.";
    setErrors(next);
    if (Object.keys(next).length) {
      setReview(false);
      showErrors(e.currentTarget);
      return;
    }
    if (!review) {
      setReview(true);
      return;
    }
    setBusy(true);
    try {
      await save({ ...draft, roomId: selected?.id, count, deposit });
    } catch (err) {
      setServerError(err.message);
      setReview(false);
      if (err.status === 409) {
        setConflict(true);
        await onConflict?.();
      }
    } finally {
      setBusy(false);
    }
  }
  return (
    <form onSubmit={submit} noValidate>
      {serverError && (
        <p role="alert" className="error mb-3">
          {serverError}
        </p>
      )}
      {review ? (
        <>
          <h3>Kiểm tra phiếu đặt</h3>
          <Summary booking={draft} />
        </>
      ) : (
        <>
          {(initial.id || conflict) && (
            <label className="mb-3 block">
              Phòng đặt
              <select
                value={draft.number}
                onChange={(e) => setDraft({ ...draft, number: e.target.value })}
              >
                {rooms.map((option) => (
                  <option key={option.number} value={option.number}>
                    {option.number} · Loại {option.type}
                  </option>
                ))}
              </select>
            </label>
          )}
          <Period draft={draft} setDraft={setDraft} error={errors.period} />
          <div className="fields">
            <Field
              label="Số khách"
              type="number"
              required
              min="1"
              max={maxGuests}
              value={draft.count}
              error={errors.count}
              onChange={(e) => setDraft({ ...draft, count: e.target.value })}
            />
            <Field
              label="Tiền cọc (đ)"
              type="number"
              min="0"
              value={draft.deposit}
              error={errors.deposit}
              onChange={(e) => setDraft({ ...draft, deposit: e.target.value })}
            />
          </div>
          <div className="flex flex-wrap items-center justify-between gap-2 mb-2">
            <h3>Người đặt phòng</h3>
            <GuestLookup
              index={0}
              demo={demo}
              select={(guest) => setDraft({ ...draft, guest })}
            />
          </div>
          <GuestFields
            guest={draft.guest}
            guestTypes={guestTypes}
            change={(guest) => setDraft({ ...draft, guest })}
            errors={errors}
          />
          <Field
            label="Ghi chú"
            maxLength={255}
            value={draft.note}
            onChange={(e) => setDraft({ ...draft, note: e.target.value })}
          />
        </>
      )}
      <footer>
        <button
          type="button"
          className="btn"
          onClick={() => (review ? setReview(false) : back())}
        >
          <Icon name="arrow_back" />
          Quay lại
        </button>
        <button className="btn primary" disabled={busy}>
          {busy ? "Đang lưu…" : review ? "Lưu phiếu đặt" : "Xem trước"}
        </button>
      </footer>
    </form>
  );
}

export function CheckInForm({
  initial,
  maxGuests,
  schedule,
  room,
  rooms = [],
  save,
  back,
  demo = true,
  guestTypes = [],
  onConflict,
}) {
  const [draft, setDraft] = useState(initial);
  const [selectedRoomNumber, setSelectedRoomNumber] = useState(room.number);
  const [guests, setGuests] = useState(() =>
    Array.from({ length: initial.count }, (_, index) =>
      index === 0 ? initial.guest : emptyGuest,
    ),
  );
  const [errors, setErrors] = useState([]);
  const showErrors = useValidationFocus(errors);
  const [period, setPeriod] = useState("");
  const [limit, setLimit] = useState(false);
  const [serverError, setServerError] = useState("");
  const [conflict, setConflict] = useState(false);
  const [busy, setBusy] = useState(false);

  const [reviewing, setReviewing] = useState(false);
  const [accepted, setAccepted] = useState([]);
  const activeRoom = rooms.find((r) => r.number === selectedRoomNumber) ?? room;

  const overlaps = guests.flatMap((g, index) =>
    schedule
      .filter(
        (s) =>
          s.checkedIn &&
          s.number !== activeRoom.number &&
          g.document.trim() &&
          s.guests?.some(
            (other) =>
              other.document.trim().toUpperCase() ===
              g.document.trim().toUpperCase(),
          ),
      )
      .map((s) => ({
        id: [s.id, activeRoom.id, g.document.trim().toUpperCase()].join(":"),
        index,
        name: g.name,
        room: s.number,
        end: s.end,
      })),
  );
  const warnings = overlaps.filter((o) => !accepted.includes(o.id));
  function replace(index, guest) {
    setGuests(guests.map((entry, i) => (i === index ? guest : entry)));
    setErrors(errors.map((err, i) => (i === index ? {} : err)));
  }

  async function submit(event) {
    event.preventDefault();
    setServerError("");
    const issue = validatePeriod(
      { ...draft, number: activeRoom.number },
      schedule,
      activeRoom,
      true,
    );
    if (guests.length > maxGuests) {
      setLimit(true);
      return;
    }
    const problems = validateGuests(guests);
    if (!demo)
      guests.forEach((g, i) => {
        if (
          !guestTypes.some(
            (t) =>
              t.status === "Đang nhận" &&
              (g.guestTypeId ? g.guestTypeId === t.id : g.type === t.name),
          )
        )
          problems[i].type = "Hãy chọn loại khách đang nhận.";
      });
    setErrors(problems);
    setPeriod(issue);
    if (issue || problems.some((err) => Object.keys(err).length))
      return showErrors(event.currentTarget);

    if (warnings.length) {
      event.currentTarget.querySelector(".bannerError button")?.focus();
      return;
    }
    if (!reviewing) {
      setReviewing(true);
      return;
    }
    setBusy(true);
    try {
      await save({
        ...draft,
        number: activeRoom.number,
        roomId: activeRoom.id,
        guest: guests[0],
        guests,
        count: guests.length,
        checkedIn: true,
        price: activeRoom.price,
        reservation: initial.id ? initial : null,
      });
    } catch (err) {
      setReviewing(false);
      setServerError(err.message);
      if (err.status === 409) {
        setConflict(true);
        await onConflict?.();
      }
    } finally {
      setBusy(false);
    }
  }
  if (reviewing && !warnings.length)
    return (
      <form onSubmit={submit}>
        <h3>Xem trước phiếu thuê · Phòng {activeRoom.number}</h3>
        <p>
          {dateLabel(draft.start)} –{" "}
          {draft.end ? dateLabel(draft.end) : "Chưa hẹn ngày trả"}
        </p>
        <p>
          Tiền cọc: {money.format(draft.deposit ?? 0)} · {guests.length} khách
        </p>
        {guests.map((g) => (
          <section className="panelCard" key={g.document}>
            <strong>
              {g.name} · {g.type}
            </strong>
            <p>
              {g.document} · {g.phone}
            </p>
            <p>{g.address}</p>
          </section>
        ))}
        <footer>
          <button
            className="btn"
            type="button"
            disabled={busy}
            onClick={() => setReviewing(false)}
          >
            Quay lại sửa
          </button>
          <button disabled={busy} className="btn primary">
            Xác nhận nhận phòng
          </button>
        </footer>
      </form>
    );
  return (
    <form noValidate onSubmit={submit}>
      {serverError && (
        <p role="alert" className="error mb-3">
          {serverError}
        </p>
      )}
      {conflict && !initial.id && rooms.length > 0 && (
        <label className="mb-3 block">
          Chọn phòng khác
          <select
            value={selectedRoomNumber}
            onChange={(e) => setSelectedRoomNumber(e.target.value)}
          >
            {rooms.map((option) => (
              <option key={option.number} value={option.number}>
                {option.number} · Loại {option.type}
              </option>
            ))}
          </select>
        </label>
      )}
      <Period draft={draft} setDraft={setDraft} error={period} stay />
      {warnings.length > 0 && (
        <div role="alert" className="bannerError">
          {warnings.map((o) => (
            <p key={o.index + ":" + o.id}>
              {o.name} đang lưu trú tại phòng {o.room}
              {o.end ? " đến " + dateLabel(o.end) + " (dự kiến)" : ""}.
            </p>
          ))}
          <button
            type="button"
            className="btn"
            onClick={(e) =>
              e.currentTarget.form
                .querySelectorAll('input[type="search"]')
                .item(warnings[0].index)
                ?.focus()
            }
          >
            Kiểm tra lại
          </button>
          <button
            type="button"
            className="btn"
            onClick={() =>
              setAccepted([...accepted, ...warnings.map((o) => o.id)])
            }
          >
            Vẫn tiếp tục
          </button>
        </div>
      )}
      <h3>
        Khách lưu trú · {guests.length}/{maxGuests}
      </h3>
      {guests.map((guest, i) => (
        <fieldset key={i}>
          <div className="flex flex-wrap justify-between items-center gap-2">
            <strong>Khách {i + 1}</strong>
            <GuestLookup
              index={i}
              demo={demo}
              select={(picked) => replace(i, picked)}
            />
            {guests.length > 1 && (
              <button
                type="button"
                className="icon"
                aria-label={"Xóa khách " + (i + 1)}
                onClick={() => {
                  setGuests(guests.filter((_, j) => i !== j));
                  setErrors([]);
                  setLimit(false);
                }}
              >
                <Icon name="delete" />
              </button>
            )}
          </div>
          <GuestFields
            guest={guest}
            change={(updated) => replace(i, updated)}
            errors={errors[i]}
            stay
            guestTypes={guestTypes}
          />
        </fieldset>
      ))}
      <button
        type="button"
        className="btn"
        onClick={() => {
          if (guests.length >= maxGuests) setLimit(true);
          else setGuests([...guests, emptyGuest]);
        }}
      >
        <Icon name="add" />
        Thêm khách
      </button>
      {(limit || guests.length > maxGuests) && (
        <p role="alert" className="error">
          Khách thứ {maxGuests + 1} vượt giới hạn {maxGuests} người mỗi phòng.
        </p>
      )}
      <footer>
        <button type="button" className="btn" onClick={back}>
          <Icon name="arrow_back" />
          Quay lại
        </button>
        <button className="btn primary" disabled={busy}>
          <Icon name="check" />
          Xem trước phiếu thuê
        </button>
      </footer>
    </form>
  );
}

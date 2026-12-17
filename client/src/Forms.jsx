import { useState } from "react";
import { ArrowLeft, Check, Plus, Trash2 } from "lucide-react";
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

function showErrors() {
  requestAnimationFrame(() =>
    document.querySelector('dialog [aria-invalid="true"]')?.focus(),
  );
}

function GuestLookup({ index, select }) {
  const [query, setQuery] = useState("");
  const keyword = query.trim().toLowerCase();
  const results = demoGuests.filter((person) =>
    [person.name, person.document, person.phone].some((value) =>
      value.toLowerCase().includes(keyword),
    ),
  );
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

function GuestFields({ guest, change, errors = {}, stay = false }) {
  const bind = (key) => ({
    value: guest[key],
    onChange: (event) => change({ ...guest, [key]: event.target.value }),
    error: errors[key],
    required: true,
  });
  return (
    <div className="fields">
      <Field label="Họ tên" maxLength={100} {...bind("name")} />
      {!stay && (
        <Field
          label="Số điện thoại"
          type="tel"
          maxLength={15}
          {...bind("phone")}
        />
      )}

      {stay && (
        <label>
          Loại khách <span className="required">*</span>
          <select
            value={guest.type}
            onChange={(event) => change({ ...guest, type: event.target.value })}
          >
            <option>Nội địa</option>
            <option>Nước ngoài</option>
          </select>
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

export function BookingForm({ initial, schedule, rooms, save, back }) {
  const [draft, setDraft] = useState(initial);
  const [errors, setErrors] = useState({});
  const [review, setReview] = useState(false);
  function submit(e) {
    e.preventDefault();
    const next = guestErrors(draft.guest);
    const selected = rooms.find((r) => r.number === draft.number);
    const period = validatePeriod(draft, schedule, selected);
    if (period) next.period = period;
    const count = Number(draft.count);
    const deposit = Number(draft.deposit);
    if (!Number.isInteger(count) || count < 1 || count > 3)
      next.count = "Mỗi phòng từ 1 đến 3 khách.";
    if (!Number.isSafeInteger(deposit) || deposit < 0)
      next.deposit = "Tiền cọc phải là số nguyên không âm.";
    setErrors(next);
    if (Object.keys(next).length) {
      setReview(false);
      showErrors();
      return;
    }
    if (review) save({ ...draft, count, deposit });
    else setReview(true);
  }
  return (
    <form onSubmit={submit} noValidate>
      {review ? (
        <>
          <h3>Kiểm tra phiếu đặt</h3>
          <Summary booking={draft} />
        </>
      ) : (
        <>
          {initial.id && (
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
              max="3"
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
          <div className="flex items-center mb-2">
            <h3>Người đặt phòng</h3>
            <GuestLookup
              index={0}
              select={(guest) => setDraft({ ...draft, guest })}
            />
          </div>
          <GuestFields
            guest={draft.guest}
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
          <ArrowLeft />
          Quay lại
        </button>
        <button className="btn primary">
          {review ? "Lưu phiếu đặt" : "Xem trước"}
        </button>
      </footer>
    </form>
  );
}

export function CheckInForm({ initial, schedule, room, save, back }) {
  const [draft, setDraft] = useState(initial);
  const [guests, setGuests] = useState(() =>
    Array.from({ length: initial.count }, (_, index) =>
      index === 0 ? initial.guest : emptyGuest,
    ),
  );
  const [errors, setErrors] = useState([]);
  const [period, setPeriod] = useState("");
  const [limit, setLimit] = useState(false);

  function replace(index, guest) {
    setGuests(guests.map((entry, i) => (i === index ? guest : entry)));
    setErrors(errors.map((err, i) => (i === index ? {} : err)));
  }
  function submit(event) {
    event.preventDefault();
    const issue = validatePeriod(draft, schedule, room, true);
    const problems = validateGuests(guests);
    setErrors(problems);
    setPeriod(issue);
    if (issue || problems.some((err) => Object.keys(err).length))
      return showErrors();
    save({
      ...draft,
      guest: guests[0],
      guests,
      count: guests.length,
      checkedIn: true,
      price: room.price,
      reservation: initial.id ? initial : null,
    });
  }
  return (
    <form noValidate onSubmit={submit}>
      <Period draft={draft} setDraft={setDraft} error={period} stay />
      <h3>Khách lưu trú · {guests.length}/3</h3>
      {guests.map((guest, i) => (
        <fieldset key={i}>
          <div className="flex justify-between items-center gap-2">
            <strong>Khách {i + 1}</strong>
            <GuestLookup index={i} select={(guest) => replace(i, guest)} />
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
                <Trash2 />
              </button>
            )}
          </div>
          <GuestFields
            guest={guest}
            change={(updated) => replace(i, updated)}
            errors={errors[i]}
            stay
          />
        </fieldset>
      ))}
      <button
        type="button"
        className="btn"
        onClick={() => {
          if (guests.length === 3) setLimit(true);
          else setGuests([...guests, emptyGuest]);
        }}
      >
        <Plus />
        Thêm khách
      </button>
      {limit && (
        <p role="alert" className="error">
          Khách thứ 4 vượt giới hạn 3 người mỗi phòng.
        </p>
      )}
      <footer>
        <button type="button" className="btn" onClick={back}>
          <ArrowLeft />
          Quay lại
        </button>
        <button className="btn primary">
          <Check />
          Xác nhận nhận phòng
        </button>
      </footer>
    </form>
  );
}

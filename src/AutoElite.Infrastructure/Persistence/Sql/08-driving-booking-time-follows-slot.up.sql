-- A slot can now be moved, so the time copied onto its bookings follows it; the copy keeps a student in one lesson at a
-- time.
CREATE FUNCTION driving_slots_move_bookings() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE driving_bookings
    SET slot_start_utc = NEW.start_utc, slot_end_utc = NEW.end_utc
    WHERE driving_slot_id = NEW.id;

    RETURN NULL;
END
$$;

CREATE TRIGGER trg_driving_slots_move_bookings
    AFTER UPDATE OF start_utc, end_utc ON driving_slots
    FOR EACH ROW
    WHEN (OLD.start_utc IS DISTINCT FROM NEW.start_utc OR OLD.end_utc IS DISTINCT FROM NEW.end_utc)
    EXECUTE FUNCTION driving_slots_move_bookings();

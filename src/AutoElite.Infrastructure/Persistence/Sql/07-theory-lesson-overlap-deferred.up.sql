-- A classroom holds at most one lesson at a time; cancelled lessons and lessons online, which have no classroom, do
-- not count. The application checks this first; the constraint keeps it true when two requests schedule at once.
-- The overlap constraints are checked at commit, so that a new schedule may replace lessons in one save.
ALTER TABLE theory_lessons
    ADD CONSTRAINT ex_theory_lessons_classroom_time
    EXCLUDE USING gist (classroom_id WITH =, tstzrange(start_utc, end_utc) WITH &&)
    WHERE (status <> 'Cancelled' AND classroom_id IS NOT NULL)
    DEFERRABLE INITIALLY DEFERRED;

ALTER TABLE theory_lessons DROP CONSTRAINT ex_theory_lessons_group_time;
ALTER TABLE theory_lessons
    ADD CONSTRAINT ex_theory_lessons_group_time
    EXCLUDE USING gist (group_id WITH =, tstzrange(start_utc, end_utc) WITH &&)
    WHERE (status <> 'Cancelled')
    DEFERRABLE INITIALLY DEFERRED;

ALTER TABLE theory_lessons DROP CONSTRAINT ex_theory_lessons_instructor_time;
ALTER TABLE theory_lessons
    ADD CONSTRAINT ex_theory_lessons_instructor_time
    EXCLUDE USING gist (instructor_id WITH =, tstzrange(start_utc, end_utc) WITH &&)
    WHERE (status <> 'Cancelled')
    DEFERRABLE INITIALLY DEFERRED;

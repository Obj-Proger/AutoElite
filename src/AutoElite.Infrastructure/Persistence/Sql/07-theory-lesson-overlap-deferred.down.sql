ALTER TABLE theory_lessons DROP CONSTRAINT IF EXISTS ex_theory_lessons_classroom_time;

ALTER TABLE theory_lessons DROP CONSTRAINT ex_theory_lessons_group_time;
ALTER TABLE theory_lessons
    ADD CONSTRAINT ex_theory_lessons_group_time
    EXCLUDE USING gist (group_id WITH =, tstzrange(start_utc, end_utc) WITH &&)
    WHERE (status <> 'Cancelled');

ALTER TABLE theory_lessons DROP CONSTRAINT ex_theory_lessons_instructor_time;
ALTER TABLE theory_lessons
    ADD CONSTRAINT ex_theory_lessons_instructor_time
    EXCLUDE USING gist (instructor_id WITH =, tstzrange(start_utc, end_utc) WITH &&)
    WHERE (status <> 'Cancelled');

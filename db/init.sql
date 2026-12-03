CREATE TABLE IF NOT EXISTS habits (
    id SERIAL PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    period TEXT NOT NULL DEFAULT 'ежедневно',
    created_at DATE NOT NULL DEFAULT CURRENT_DATE,
    archived BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS checkins (
    id SERIAL PRIMARY KEY,
    habit_id INTEGER NOT NULL REFERENCES habits(id) ON DELETE CASCADE,
    checkin_date DATE NOT NULL DEFAULT CURRENT_DATE,
    UNIQUE (habit_id, checkin_date)
);

CREATE INDEX IF NOT EXISTS idx_checkins_habit_date
    ON checkins (habit_id, checkin_date DESC);

INSERT INTO habits (name, period, created_at)
VALUES
    ('Зарядка', 'ежедневно', CURRENT_DATE - 20),
    ('Чтение', 'ежедневно', CURRENT_DATE - 14),
    ('Прогулка', '3 раза в неделю', CURRENT_DATE - 7)
ON CONFLICT (name) DO NOTHING;

INSERT INTO checkins (habit_id, checkin_date)
SELECT h.id, CURRENT_DATE - d
FROM habits h
CROSS JOIN generate_series(0, 4) AS d
WHERE h.name = 'Зарядка'
ON CONFLICT (habit_id, checkin_date) DO NOTHING;

INSERT INTO checkins (habit_id, checkin_date)
SELECT h.id, CURRENT_DATE - d
FROM habits h
CROSS JOIN generate_series(0, 2) AS d
WHERE h.name = 'Чтение'
ON CONFLICT (habit_id, checkin_date) DO NOTHING;

INSERT INTO checkins (habit_id, checkin_date)
SELECT h.id, CURRENT_DATE - d
FROM habits h
CROSS JOIN generate_series(1, 3) AS d
WHERE h.name = 'Прогулка'
ON CONFLICT (habit_id, checkin_date) DO NOTHING;

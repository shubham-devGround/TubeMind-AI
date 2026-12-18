CREATE TABLE IF NOT EXISTS videos (
    video_id TEXT PRIMARY KEY,
    chunk_count INTEGER NOT NULL,
    created_utc TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS chunks (
    video_id TEXT NOT NULL,
    chunk_id INTEGER NOT NULL,
    start_seconds REAL NOT NULL,
    text TEXT NOT NULL,
    PRIMARY KEY (video_id, chunk_id),
    FOREIGN KEY (video_id) REFERENCES videos(video_id)
);

CREATE INDEX IF NOT EXISTS idx_chunks_video ON chunks(video_id);

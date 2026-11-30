-- ============================================================
-- BIRa v2 migration
-- Run this in the Supabase SQL editor (Dashboard → SQL Editor).
-- ============================================================

-- ── 1. businesses: add registration date ────────────────────
ALTER TABLE businesses ADD COLUMN IF NOT EXISTS registered_on date;

-- ── 2. deadlines: custom + is_hidden columns ─────────────────
ALTER TABLE deadlines ADD COLUMN IF NOT EXISTS is_custom    boolean NOT NULL DEFAULT false;
ALTER TABLE deadlines ADD COLUMN IF NOT EXISTS custom_note  text;
ALTER TABLE deadlines ADD COLUMN IF NOT EXISTS is_hidden    boolean NOT NULL DEFAULT false;

-- Cascade delete when a business is removed
ALTER TABLE deadlines DROP CONSTRAINT IF EXISTS deadlines_business_id_fkey;
ALTER TABLE deadlines ADD CONSTRAINT deadlines_business_id_fkey
  FOREIGN KEY (business_id) REFERENCES businesses(id) ON DELETE CASCADE;

-- ── 3. forum_threads: edit + hide ───────────────────────────
ALTER TABLE forum_threads ADD COLUMN IF NOT EXISTS is_hidden  boolean NOT NULL DEFAULT false;
ALTER TABLE forum_threads ADD COLUMN IF NOT EXISTS is_edited  boolean NOT NULL DEFAULT false;
ALTER TABLE forum_threads ADD COLUMN IF NOT EXISTS edited_at  timestamptz;

-- ── 4. forum_replies: edit + hide ───────────────────────────
ALTER TABLE forum_replies ADD COLUMN IF NOT EXISTS is_hidden  boolean NOT NULL DEFAULT false;
ALTER TABLE forum_replies ADD COLUMN IF NOT EXISTS is_edited  boolean NOT NULL DEFAULT false;
ALTER TABLE forum_replies ADD COLUMN IF NOT EXISTS edited_at  timestamptz;

-- ── 5. forum_reports ────────────────────────────────────────
CREATE TABLE IF NOT EXISTS forum_reports (
  id          bigserial   PRIMARY KEY,
  reporter_id uuid        NOT NULL REFERENCES auth.users ON DELETE CASCADE,
  target_type text        NOT NULL CHECK (target_type IN ('thread', 'reply')),
  target_id   bigint      NOT NULL,
  reason      text        NOT NULL,
  note        text,
  resolved    boolean     NOT NULL DEFAULT false,
  created_at  timestamptz NOT NULL DEFAULT now()
);

-- RLS: users insert their own; admins read all.
ALTER TABLE forum_reports ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "reporters insert own" ON forum_reports;
CREATE POLICY "reporters insert own" ON forum_reports
  FOR INSERT WITH CHECK (reporter_id = auth.uid());

DROP POLICY IF EXISTS "admins read all reports" ON forum_reports;
CREATE POLICY "admins read all reports" ON forum_reports
  FOR SELECT USING (
    (SELECT account_type FROM profiles WHERE id = auth.uid()) = 'admin'
  );

DROP POLICY IF EXISTS "admins update reports" ON forum_reports;
CREATE POLICY "admins update reports" ON forum_reports
  FOR UPDATE USING (
    (SELECT account_type FROM profiles WHERE id = auth.uid()) = 'admin'
  );

-- ── 6. notification_prefs ────────────────────────────────────
CREATE TABLE IF NOT EXISTS notification_prefs (
  user_id       uuid    PRIMARY KEY REFERENCES auth.users ON DELETE CASCADE,
  days_before   int     NOT NULL DEFAULT 7,
  email_enabled boolean NOT NULL DEFAULT false,
  updated_at    timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE notification_prefs ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "own prefs" ON notification_prefs;
CREATE POLICY "own prefs" ON notification_prefs
  USING (user_id = auth.uid())
  WITH CHECK (user_id = auth.uid());

-- ── 7. RPC: verify_reply (admin only) ───────────────────────
CREATE OR REPLACE FUNCTION verify_reply(p_reply_id bigint)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  UPDATE forum_replies SET is_verified = true WHERE id = p_reply_id;
END;
$$;

-- ── 8. RPC: unverify_reply (admin only) ─────────────────────
CREATE OR REPLACE FUNCTION unverify_reply(p_reply_id bigint)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  UPDATE forum_replies SET is_verified = false WHERE id = p_reply_id;
END;
$$;

-- ── 9. RPC: hide_thread / hide_reply (admin only) ───────────
CREATE OR REPLACE FUNCTION set_thread_hidden(p_thread_id bigint, p_hidden boolean)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  UPDATE forum_threads SET is_hidden = p_hidden WHERE id = p_thread_id;
END;
$$;

CREATE OR REPLACE FUNCTION set_reply_hidden(p_reply_id bigint, p_hidden boolean)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  UPDATE forum_replies SET is_hidden = p_hidden WHERE id = p_reply_id;
END;
$$;

-- ── 10. RPC: delete_thread / delete_reply (admin only) ──────
CREATE OR REPLACE FUNCTION delete_thread(p_thread_id bigint)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  DELETE FROM forum_threads WHERE id = p_thread_id;
END;
$$;

CREATE OR REPLACE FUNCTION delete_reply(p_reply_id bigint)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  DELETE FROM forum_replies WHERE id = p_reply_id;
END;
$$;

-- ── 11. RPC: resolve_report (admin only) ─────────────────────
CREATE OR REPLACE FUNCTION resolve_report(p_report_id bigint)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER AS $$
BEGIN
  IF (SELECT account_type FROM profiles WHERE id = auth.uid()) <> 'admin' THEN
    RAISE EXCEPTION 'not_admin';
  END IF;
  UPDATE forum_reports SET resolved = true WHERE id = p_report_id;
END;
$$;

-- ── 12. Server-side rate limiting on forum posts ─────────────
CREATE OR REPLACE FUNCTION enforce_forum_rate_limit()
RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
  recent_count int;
BEGIN
  IF TG_TABLE_NAME = 'forum_threads' THEN
    SELECT count(*) INTO recent_count
    FROM forum_threads
    WHERE user_id = NEW.user_id AND created_at > now() - interval '60 seconds';
    IF recent_count >= 1 THEN
      RAISE EXCEPTION 'rate_limit: please wait 60 seconds between new threads';
    END IF;
  ELSIF TG_TABLE_NAME = 'forum_replies' THEN
    SELECT count(*) INTO recent_count
    FROM forum_replies
    WHERE user_id = NEW.user_id AND created_at > now() - interval '30 seconds';
    IF recent_count >= 1 THEN
      RAISE EXCEPTION 'rate_limit: please wait 30 seconds between replies';
    END IF;
  END IF;
  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_rate_limit_threads ON forum_threads;
CREATE TRIGGER trg_rate_limit_threads
  BEFORE INSERT ON forum_threads
  FOR EACH ROW EXECUTE FUNCTION enforce_forum_rate_limit();

DROP TRIGGER IF EXISTS trg_rate_limit_replies ON forum_replies;
CREATE TRIGGER trg_rate_limit_replies
  BEFORE INSERT ON forum_replies
  FOR EACH ROW EXECUTE FUNCTION enforce_forum_rate_limit();

-- ── 13. Update existing forum_threads RLS to hide hidden posts ─
-- (adjust to match your existing policy names; drop and recreate)
DROP POLICY IF EXISTS "users read own threads" ON forum_threads;
DROP POLICY IF EXISTS "anyone read threads" ON forum_threads;

CREATE POLICY "read visible threads" ON forum_threads
  FOR SELECT USING (
    is_hidden = false
    OR (SELECT account_type FROM profiles WHERE id = auth.uid()) = 'admin'
  );

DROP POLICY IF EXISTS "read visible replies" ON forum_replies;
CREATE POLICY "read visible replies" ON forum_replies
  FOR SELECT USING (
    is_hidden = false
    OR (SELECT account_type FROM profiles WHERE id = auth.uid()) = 'admin'
  );

-- ── 14. Allow authors to edit their own forum threads/replies ─
DROP POLICY IF EXISTS "authors update own threads" ON forum_threads;
CREATE POLICY "authors update own threads" ON forum_threads
  FOR UPDATE USING (user_id = auth.uid())
  WITH CHECK (user_id = auth.uid());

DROP POLICY IF EXISTS "authors update own replies" ON forum_replies;
CREATE POLICY "authors update own replies" ON forum_replies
  FOR UPDATE USING (user_id = auth.uid())
  WITH CHECK (user_id = auth.uid());

-- ── 15. Allow owners to delete businesses & custom deadlines ──
DROP POLICY IF EXISTS "owners delete own businesses" ON businesses;
CREATE POLICY "owners delete own businesses" ON businesses
  FOR DELETE USING (user_id = auth.uid());

DROP POLICY IF EXISTS "owners delete own deadlines" ON deadlines;
CREATE POLICY "owners delete own deadlines" ON deadlines
  FOR DELETE USING (
    business_id IN (SELECT id FROM businesses WHERE user_id = auth.uid())
  );

-- ── 16. Prevent non-admins from escalating account_type to admin
CREATE OR REPLACE FUNCTION prevent_admin_self_escalation()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
  IF auth.uid() IS NOT NULL
     AND NEW.account_type = 'admin'
     AND OLD.account_type IS DISTINCT FROM 'admin' THEN
    RAISE EXCEPTION 'cannot_assign_admin_role';
  END IF;
  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_prevent_admin_escalation ON profiles;
CREATE TRIGGER trg_prevent_admin_escalation
  BEFORE UPDATE ON profiles
  FOR EACH ROW EXECUTE FUNCTION prevent_admin_self_escalation();

-- ── 17. Table, sequence, and RPC grants for authenticated users
GRANT SELECT, INSERT, UPDATE ON TABLE forum_threads TO authenticated;
GRANT SELECT, INSERT, UPDATE ON TABLE forum_replies TO authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE businesses TO authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE deadlines TO authenticated;
GRANT SELECT, INSERT, UPDATE ON TABLE forum_reports TO authenticated;
GRANT USAGE, SELECT ON SEQUENCE forum_reports_id_seq TO authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE notification_prefs TO authenticated;

GRANT EXECUTE ON FUNCTION verify_reply(bigint) TO authenticated;
GRANT EXECUTE ON FUNCTION unverify_reply(bigint) TO authenticated;
GRANT EXECUTE ON FUNCTION set_thread_hidden(bigint, boolean) TO authenticated;
GRANT EXECUTE ON FUNCTION set_reply_hidden(bigint, boolean) TO authenticated;
GRANT EXECUTE ON FUNCTION delete_thread(bigint) TO authenticated;
GRANT EXECUTE ON FUNCTION delete_reply(bigint) TO authenticated;
GRANT EXECUTE ON FUNCTION resolve_report(bigint) TO authenticated;

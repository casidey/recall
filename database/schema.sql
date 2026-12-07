-- =====================================================================
-- Recall database schema (Supabase / Postgres)
--
-- How to run: Supabase Dashboard -> SQL Editor -> New query -> paste this
-- whole file -> Run.
--
-- Safe to run again: tables are only created when missing, and policies,
-- the trigger and its function are replaced. No data is deleted.
-- =====================================================================

-- ---------------------------------------------------------------------
-- Tables
-- ---------------------------------------------------------------------

-- One row per account: settings. Created automatically on sign-up (trigger below).
create table if not exists public.profiles (
  user_id           uuid primary key references auth.users (id) on delete cascade,
  leetcode_username text check (length(leetcode_username) <= 40),
  daily_cap         integer not null default 10 check (daily_cap between 1 and 200),
  last_synced_at    timestamptz,   -- last LeetCode sync; null means the next sync is the first
  created_at        timestamptz not null default now()
);

-- A solved problem in a user's library, with its review schedule.
create table if not exists public.problems (
  id                  uuid primary key default gen_random_uuid(),
  user_id             uuid not null default auth.uid() references auth.users (id) on delete cascade,
  number              integer,
  title               text not null check (length(trim(title)) between 1 and 200),
  slug                text check (slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),   -- LeetCode URL slug, e.g. coin-change
  url                 text,
  difficulty          text not null check (difficulty in ('easy', 'medium', 'hard')),
  structures          text[] not null default '{}',   -- what the data is: Array, Tree…
  techniques          text[] not null default '{}',   -- how it is solved: Dynamic programming…
  notes               text not null default '' check (length(notes) <= 10000),
  hints               text[] not null default '{}' check (cardinality(hints) <= 3),
  first_solve_seconds integer check (first_solve_seconds >= 0),
  source              text not null default 'manual' check (source in ('manual', 'leetcode')),
  created_at          timestamptz not null default now(),
  -- schedule (modified SM-2, see Recall/Domain/Scheduler.cs)
  ease                double precision not null default 2.5 check (ease between 1.3 and 3.0),
  interval_days       integer not null default 0 check (interval_days >= 0),
  due_date            date not null default current_date,   -- the user's local calendar date
  reps                integer not null default 0,
  lapses              integer not null default 0,
  last_rating         smallint check (last_rating between 1 and 4),
  last_hints_used     smallint check (last_hints_used >= 0),
  last_reviewed_at    timestamptz
);

create index if not exists problems_user_due_idx on public.problems (user_id, due_date);
-- One copy of each LeetCode problem per user.
create unique index if not exists problems_user_slug_idx on public.problems (user_id, slug) where slug is not null;

-- Review log: one row per attempt. The first solve counts as one.
create table if not exists public.reviews (
  id          uuid primary key default gen_random_uuid(),
  user_id     uuid not null default auth.uid() references auth.users (id) on delete cascade,
  problem_id  uuid not null references public.problems (id) on delete cascade,
  reviewed_at timestamptz not null default now(),
  raw_rating  smallint not null check (raw_rating between 1 and 4),   -- what the user clicked
  rating      smallint not null check (rating between 1 and 4),       -- after the hint and time caps
  hints_used  smallint not null default 0 check (hints_used between 0 and 3),
  seconds     integer check (seconds >= 0),
  approach    text not null default '' check (length(approach) <= 10000)
);

create index if not exists reviews_user_time_idx on public.reviews (user_id, reviewed_at);
create index if not exists reviews_problem_idx on public.reviews (problem_id);

-- LeetCode inbox: accepted submissions waiting to be rated.
create table if not exists public.inbox_items (
  id            uuid primary key default gen_random_uuid(),
  user_id       uuid not null default auth.uid() references auth.users (id) on delete cascade,
  submission_id text not null,
  slug          text not null,
  title         text not null,
  number        integer,
  difficulty    text not null check (difficulty in ('easy', 'medium', 'hard')),
  lc_tags       text[] not null default '{}',
  solved_at     timestamptz not null,
  unique (user_id, submission_id)
);

-- Shared cache of LeetCode problem details (the same for everyone), so each
-- problem is fetched from LeetCode once. Problem statements are never stored.
create table if not exists public.lc_problems (
  slug         text primary key check (slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),
  number       integer,
  title        text not null,
  difficulty   text not null check (difficulty in ('easy', 'medium', 'hard')),
  lc_tags      text[] not null default '{}',
  is_paid_only boolean not null default false,
  fetched_at   timestamptz not null default now()
);

-- ---------------------------------------------------------------------
-- New users get a profile row
-- ---------------------------------------------------------------------

create or replace function public.handle_new_user() returns trigger
language plpgsql security definer set search_path = '' as $$
begin
  insert into public.profiles (user_id) values (new.id) on conflict do nothing;
  return new;
end;
$$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created
  after insert on auth.users
  for each row execute function public.handle_new_user();

-- Profiles for accounts created before this script ran.
insert into public.profiles (user_id) select id from auth.users on conflict do nothing;

-- ---------------------------------------------------------------------
-- Locks: grants say WHAT signed-in users may do, policies say WHICH ROWS
-- (only their own). Signed-out visitors (anon) get nothing.
-- The optional background sync uses the service-role key, which bypasses these.
-- ---------------------------------------------------------------------

revoke all on public.profiles, public.problems, public.reviews, public.inbox_items, public.lc_problems from anon;
grant select, insert, update         on public.profiles    to authenticated;
grant select, insert, update, delete on public.problems    to authenticated;
grant select, insert, update, delete on public.reviews     to authenticated;
grant select, insert, delete         on public.inbox_items to authenticated;
grant select, insert, update         on public.lc_problems to authenticated;

alter table public.profiles    enable row level security;
alter table public.problems    enable row level security;
alter table public.reviews     enable row level security;
alter table public.inbox_items enable row level security;
alter table public.lc_problems enable row level security;

drop policy if exists "own_rows" on public.profiles;
create policy "own_rows" on public.profiles for all to authenticated
  using (user_id = (select auth.uid())) with check (user_id = (select auth.uid()));

drop policy if exists "own_rows" on public.problems;
create policy "own_rows" on public.problems for all to authenticated
  using (user_id = (select auth.uid())) with check (user_id = (select auth.uid()));

drop policy if exists "own_rows" on public.reviews;
create policy "own_rows" on public.reviews for all to authenticated
  using (user_id = (select auth.uid()))
  with check (user_id = (select auth.uid())
              and exists (select 1 from public.problems p where p.id = problem_id and p.user_id = (select auth.uid())));

drop policy if exists "own_rows" on public.inbox_items;
create policy "own_rows" on public.inbox_items for all to authenticated
  using (user_id = (select auth.uid())) with check (user_id = (select auth.uid()));

-- Everyone signed in shares the LeetCode cache.
drop policy if exists "shared_cache_read" on public.lc_problems;
create policy "shared_cache_read" on public.lc_problems for select to authenticated using (true);
drop policy if exists "shared_cache_write" on public.lc_problems;
create policy "shared_cache_write" on public.lc_problems for insert to authenticated with check (true);
drop policy if exists "shared_cache_refresh" on public.lc_problems;
create policy "shared_cache_refresh" on public.lc_problems for update to authenticated using (true) with check (true);

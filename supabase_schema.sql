create table if not exists station_items (
  id uuid primary key default gen_random_uuid(),
  account_phone text not null,
  title text not null,
  details text not null default '',
  status text not null default 'Odottaa',
  updated_by text not null default '',
  updated_at timestamptz not null default now()
);

create index if not exists idx_station_items_phone
  on station_items (account_phone, updated_at desc);

alter table station_items enable row level security;

create policy "Allow access to station_items"
  on station_items
  for all
  using (true)
  with check (true);

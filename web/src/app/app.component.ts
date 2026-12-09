import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, Priority, Status, Task } from './api.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule],
  template: `
    <header class="top">
      <div class="wrap head">
        <h1>Task Board</h1>
        <span class="count">{{ tasks().length }} cards</span>
      </div>
    </header>

    <main class="wrap">
      <section class="add">
        <form (ngSubmit)="add()" class="row">
          <input name="t" placeholder="New card title" [(ngModel)]="title" maxlength="80" />
          <input name="d" placeholder="Details (optional)" [(ngModel)]="description" maxlength="400" />
          <select name="p" [(ngModel)]="priority">
            <option>Low</option><option>Medium</option><option>High</option>
          </select>
          <button type="submit">Add to To do</button>
        </form>
        @if (error()) { <p class="err">{{ error() }}</p> }
      </section>

      <div class="board">
        @for (col of columns; track col.status) {
          <section class="col" [class.over]="overCol() === col.status"
                   (dragover)="onOver($event, col.status)" (dragleave)="overCol.set(null)"
                   (drop)="onDrop($event, col.status)">
            <h2>{{ col.label }} <small>{{ byStatus()[col.status].length }}</small></h2>
            @for (t of byStatus()[col.status]; track t.id; let i = $index) {
              <article class="card" draggable="true" [class.dragging]="dragId() === t.id"
                       (dragstart)="onDragStart($event, t)" (dragend)="dragId.set(null)"
                       (dragover)="onOverCard($event, col.status, i)">
                <div class="card-top">
                  <span class="pri" [class]="'pri ' + t.priority.toLowerCase()">{{ t.priority }}</span>
                  <button class="x" (click)="remove(t)" aria-label="Delete card">×</button>
                </div>
                <b>{{ t.title }}</b>
                @if (t.description) { <p>{{ t.description }}</p> }
              </article>
            } @empty {
              <p class="empty">Drop a card here</p>
            }
          </section>
        }
      </div>
    </main>
  `,
  styles: [`
    :host { display:block; min-height:100vh; background:#f3f4f8; color:#1d2236; font-family: system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif; }
    .wrap { max-width: 1040px; margin: 0 auto; padding: 0 16px; }
    .top { background:#fff; border-bottom:1px solid #e3e6ef; }
    .head { display:flex; justify-content:space-between; align-items:center; height:64px; }
    h1 { font-size:20px; margin:0; } .count { color:#6b7390; font-size:14px; }
    main.wrap { padding-top:20px; padding-bottom:40px; display:grid; gap:16px; }
    input, select, button { font:inherit; padding:9px 11px; border:1px solid #d3d8e6; border-radius:8px; background:#fff; min-width:0; box-sizing:border-box; }
    .row { display:grid; grid-template-columns: 1.2fr 1.6fr 110px auto; gap:10px; }
    button[type=submit] { background:#6d5ef5; color:#fff; border-color:#6d5ef5; font-weight:600; cursor:pointer; }
    .err { color:#d93a3a; margin:8px 0 0; font-size:13px; }
    .board { display:grid; grid-template-columns:repeat(3, minmax(0,1fr)); gap:14px; align-items:start; }
    .col { background:#e8eaf3; border-radius:12px; padding:12px; min-height:140px; border:2px solid transparent; }
    .col.over { border-color:#6d5ef5; background:#e2e0fb; }
    .col h2 { font-size:14px; margin:2px 4px 12px; text-transform:uppercase; letter-spacing:.06em; color:#4a5272; display:flex; justify-content:space-between; }
    .col h2 small { background:#fff; border-radius:99px; padding:1px 9px; font-size:12px; }
    .card { background:#fff; border:1px solid #e3e6ef; border-radius:10px; padding:12px; margin-bottom:10px; cursor:grab; box-shadow:0 1px 2px rgba(20,25,50,.05); }
    .card.dragging { opacity:.4; }
    .card b { display:block; margin-top:6px; }
    .card p { margin:4px 0 0; color:#6b7390; font-size:14px; }
    .card-top { display:flex; justify-content:space-between; align-items:center; }
    .pri { font-size:11px; font-weight:700; padding:2px 8px; border-radius:99px; text-transform:uppercase; letter-spacing:.04em; }
    .pri.low { background:#e3f5ea; color:#1a7f43; } .pri.medium { background:#fff2d6; color:#a56a00; } .pri.high { background:#fde3e3; color:#c42b2b; }
    .x { border:0; background:none; color:#9aa1bb; font-size:20px; cursor:pointer; padding:0 4px; line-height:1; }
    .empty { color:#8b92ad; text-align:center; font-size:14px; margin:18px 0; }
    @media (max-width: 760px) { .board { grid-template-columns:minmax(0,1fr); } .row { grid-template-columns:minmax(0,1fr); } }
  `]
})
export class AppComponent implements OnInit {
  private api = inject(ApiService);

  readonly columns: { status: Status; label: string }[] = [
    { status: 'Todo', label: 'To do' }, { status: 'Doing', label: 'In progress' }, { status: 'Done', label: 'Done' }
  ];

  tasks = signal<Task[]>([]);
  byStatus = computed(() => {
    const out: Record<Status, Task[]> = { Todo: [], Doing: [], Done: [] };
    for (const t of [...this.tasks()].sort((a, b) => a.position - b.position)) out[t.status].push(t);
    return out;
  });

  title = ''; description = ''; priority: Priority = 'Medium';
  error = signal('');
  dragId = signal<number | null>(null);
  overCol = signal<Status | null>(null);
  private overIndex = -1;

  ngOnInit() { this.load(); }
  load() { this.api.list().subscribe(t => this.tasks.set(t)); }

  add() {
    this.error.set('');
    this.api.add(this.title, this.description, this.priority).subscribe({
      next: () => { this.title = ''; this.description = ''; this.load(); },
      error: e => this.error.set(typeof e.error === 'string' ? e.error : 'Could not add the card.')
    });
  }

  remove(t: Task) { this.api.remove(t.id).subscribe(() => this.load()); }

  onDragStart(e: DragEvent, t: Task) {
    this.dragId.set(t.id);
    e.dataTransfer?.setData('text/plain', String(t.id));
    if (e.dataTransfer) e.dataTransfer.effectAllowed = 'move';
  }

  onOver(e: DragEvent, s: Status) { e.preventDefault(); this.overCol.set(s); this.overIndex = -1; }
  onOverCard(e: DragEvent, s: Status, i: number) {
    e.preventDefault(); e.stopPropagation(); this.overCol.set(s);
    const r = (e.currentTarget as HTMLElement).getBoundingClientRect();
    this.overIndex = e.clientY < r.top + r.height / 2 ? i : i + 1;
  }

  onDrop(e: DragEvent, s: Status) {
    e.preventDefault();
    const id = this.dragId();
    this.overCol.set(null); this.dragId.set(null);
    if (id === null) return;
    const col = this.byStatus()[s];
    let index = this.overIndex < 0 ? col.length : this.overIndex;
    const from = col.findIndex(t => t.id === id);
    if (from >= 0 && from < index) index--;   // the card leaves its slot first
    this.overIndex = -1;
    this.api.move(id, s, index).subscribe(() => this.load());
  }
}

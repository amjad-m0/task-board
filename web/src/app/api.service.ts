import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export type Status = 'Todo' | 'Doing' | 'Done';
export type Priority = 'Low' | 'Medium' | 'High';

export interface Task {
  id: number; title: string; description: string | null;
  status: Status; priority: Priority; position: number;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);

  list() { return this.http.get<Task[]>('/api/tasks'); }

  add(title: string, description: string, priority: Priority) {
    return this.http.post<Task>('/api/tasks', { title, description, priority });
  }

  move(id: number, status: Status, index: number) {
    return this.http.post<Task>(`/api/tasks/${id}/move`, { status, index });
  }

  remove(id: number) { return this.http.delete<void>(`/api/tasks/${id}`); }
}

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { exhaustMap, takeWhile, timer } from 'rxjs';
import { Scan, isPending } from './models';

@Injectable({ providedIn: 'root' })
export class ScansService {
  private readonly http = inject(HttpClient);
  list() {
    return this.http.get<Scan[]>('/api/scans');
  }
  get(id: string) {
    return this.http.get<Scan>(`/api/scans/${encodeURIComponent(id)}`);
  }
  watch(id: string) {
    return timer(0, 2000).pipe(
      exhaustMap(() => this.get(id)),
      takeWhile(isPending, true),
    );
  }
  photo(id: string) {
    return this.http.get(`/api/scans/${encodeURIComponent(id)}/photo`, { responseType: 'blob' });
  }
  upload(file: File) {
    const data = new FormData();
    data.append('file', file, file.name);
    return this.http.post<Scan>('/api/scans', data);
  }
  rename(id: string, name: string) {
    return this.http.patch<Scan>(`/api/scans/${encodeURIComponent(id)}`, { name });
  }
  delete(id: string) {
    return this.http.delete<void>(`/api/scans/${encodeURIComponent(id)}`);
  }
}

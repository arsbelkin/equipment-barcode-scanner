import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Equipment } from './models';

@Injectable({ providedIn: 'root' })
export class EquipmentService {
  private readonly http = inject(HttpClient);
  get(id: string) {
    return this.http.get<Equipment>(`/api/equipment/${encodeURIComponent(id)}`);
  }
}

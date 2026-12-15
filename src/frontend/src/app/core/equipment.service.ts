import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Equipment,
  EquipmentFilter,
  EquipmentSave,
  EquipmentType,
  EquipmentTypeSave,
  ProductionObject,
  ProductionObjectSave,
} from './models';

@Injectable({ providedIn: 'root' })
export class EquipmentService {
  private readonly http = inject(HttpClient);
  list(filter: EquipmentFilter = {}) {
    let params = new HttpParams();
    if (filter.equipmentTypeId) params = params.set('equipmentTypeId', filter.equipmentTypeId);
    if (filter.productionObjectId)
      params = params.set('productionObjectId', filter.productionObjectId);
    return this.http.get<Equipment[]>('/api/equipment', { params });
  }
  get(id: string) {
    return this.http.get<Equipment>(`/api/equipment/${encodeURIComponent(id)}`);
  }
  create(dto: EquipmentSave) {
    return this.http.post<Equipment>('/api/equipment', dto);
  }
  update(id: string, dto: EquipmentSave) {
    return this.http.put<Equipment>(`/api/equipment/${encodeURIComponent(id)}`, dto);
  }
  delete(id: string) {
    return this.http.delete<void>(`/api/equipment/${encodeURIComponent(id)}`);
  }
  types() {
    return this.http.get<EquipmentType[]>('/api/equipment-types');
  }
  createType(dto: EquipmentTypeSave) {
    return this.http.post<EquipmentType>('/api/equipment-types', dto);
  }
  updateType(id: string, dto: EquipmentTypeSave) {
    return this.http.put<EquipmentType>(`/api/equipment-types/${encodeURIComponent(id)}`, dto);
  }
  deleteType(id: string) {
    return this.http.delete<void>(`/api/equipment-types/${encodeURIComponent(id)}`);
  }
  objects() {
    return this.http.get<ProductionObject[]>('/api/production-objects');
  }
  createObject(dto: ProductionObjectSave) {
    return this.http.post<ProductionObject>('/api/production-objects', dto);
  }
  updateObject(id: string, dto: ProductionObjectSave) {
    return this.http.put<ProductionObject>(
      `/api/production-objects/${encodeURIComponent(id)}`,
      dto,
    );
  }
  deleteObject(id: string) {
    return this.http.delete<void>(`/api/production-objects/${encodeURIComponent(id)}`);
  }
}

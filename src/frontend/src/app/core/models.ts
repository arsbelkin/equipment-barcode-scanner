export interface UserInfo {
  id: string;
  email: string;
  isAdmin: boolean;
  createdTime: string;
}
export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserInfo;
  tokenType: string;
}
export interface Credentials {
  email: string;
  password: string;
  password2?: string;
}
export type ScanStatus = 'Uploaded' | 'Queued' | 'Completed' | 'Failed' | 'NotRecognized';
export interface ScanCode {
  text: string;
  format: string;
  equipmentId: string | null;
}
export interface Scan {
  id: string;
  name: string;
  originalFileName: string;
  contentType: string;
  size: number;
  createdTime: string;
  status: ScanStatus;
  codes: ScanCode[];
  error: string | null;
  completedTime: string | null;
}
export interface EquipmentType {
  id: string;
  code: string;
  name: string;
}
export interface ProductionObject {
  id: string;
  code: string;
  name: string;
  type: string;
  location: string;
  description: string | null;
}
export interface Equipment {
  id: string;
  code: string;
  name: string;
  equipmentType: EquipmentType;
  productionObject: ProductionObject;
  manufacturer: string | null;
  model: string | null;
  serialNumber: string | null;
  location: string | null;
  description: string | null;
  parameters: Record<string, string | number | boolean | null>;
}
export type EquipmentSave = Omit<Equipment, 'id' | 'equipmentType' | 'productionObject'> & {
  equipmentTypeId: string;
  productionObjectId: string;
};
export type EquipmentTypeSave = Omit<EquipmentType, 'id'>;
export type ProductionObjectSave = Omit<ProductionObject, 'id'>;
export interface EquipmentFilter {
  equipmentTypeId?: string;
  productionObjectId?: string;
}
export const isPending = (scan: Scan): boolean =>
  scan.status === 'Uploaded' || scan.status === 'Queued';

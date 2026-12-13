export enum AssetStatus {
  InStock = 0,
  Assigned = 1,
  Retired = 2,
  Repair = 3
}

export const ASSET_STATUS_LABELS: Record<AssetStatus, string> = {
  [AssetStatus.InStock]: 'In stock',
  [AssetStatus.Assigned]: 'Assigned',
  [AssetStatus.Retired]: 'Retired',
  [AssetStatus.Repair]: 'In repair'
};

export const ASSET_STATUS_CLASSES: Record<AssetStatus, string> = {
  [AssetStatus.InStock]: 'status-instock',
  [AssetStatus.Assigned]: 'status-assigned',
  [AssetStatus.Retired]: 'status-retired',
  [AssetStatus.Repair]: 'status-repair'
};

export interface Employee {
  id: number;
  fullName: string;
  email: string;
  department: string;
  position: string;
  hireDate: string;
}

export interface Asset {
  id: number;
  name: string;
  type: string;
  serialNumber: string;
  purchaseDate: string;
  status: AssetStatus;
  assignedToEmployeeId?: number | null;
  assignedToEmployee?: Employee | null;
}

export interface InventoryItem {
  id: number;
  name: string;
  sku: string;
  quantity: number;
  category: string;
  location: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  fullName: string;
  email: string;
  role: string;
}

export interface ActivityLog {
  id: number;
  userName: string;
  action: string;
  entityType: string;
  entityName: string;
  timestamp: string;
}

export type AiChatRole = 'user' | 'assistant';

export interface AiChatMessage {
  role: AiChatRole;
  content: string;
}

export interface AiAskRequest {
  message: string;
  history: AiChatMessage[];
}

export interface AiAskResponse {
  reply: string;
}
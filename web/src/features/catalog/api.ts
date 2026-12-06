import { apiFetch } from "@/lib/api";

export type CatalogService = {
  id: string;
  name: string;
  defaultRate: number;
  hsCode: string;
  lineType: number;
  sortOrder: number;
  isActive?: boolean;
};

export type CatalogServiceInput = {
  name: string;
  defaultRate: number;
  hsCode: string;
  lineType: number;
  sortOrder: number;
  isActive: boolean;
};

export async function fetchCatalogServices(): Promise<CatalogService[]> {
  const res = await apiFetch("/api/v1/catalog/services");
  return res.json();
}

export async function fetchCatalogServicesAdmin(): Promise<CatalogService[]> {
  const res = await apiFetch("/api/v1/catalog/services?includeInactive=true");
  return res.json();
}

export async function createCatalogService(body: CatalogServiceInput): Promise<CatalogService> {
  const res = await apiFetch("/api/v1/catalog/services", { method: "POST", body: JSON.stringify(body) });
  return res.json();
}

export async function updateCatalogService(id: string, body: CatalogServiceInput): Promise<CatalogService> {
  const res = await apiFetch(`/api/v1/catalog/services/${id}`, { method: "PUT", body: JSON.stringify(body) });
  return res.json();
}
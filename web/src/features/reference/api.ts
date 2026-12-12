import { apiFetch } from "@/lib/api";

export type ProvinceOption = { sortOrder: number; name: string };
export type DistrictOption = { sortOrder: number; name: string };

export async function fetchProvinces(): Promise<ProvinceOption[]> {
  const res = await apiFetch("/api/v1/reference/provinces");
  return res.json() as Promise<ProvinceOption[]>;
}

export async function fetchDistricts(province: string): Promise<DistrictOption[]> {
  const encoded = encodeURIComponent(province);
  const res = await apiFetch(`/api/v1/reference/provinces/${encoded}/districts`);
  return res.json() as Promise<DistrictOption[]>;
}
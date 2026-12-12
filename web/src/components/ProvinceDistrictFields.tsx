import { useEffect, useState } from "react";
import { fetchDistricts, fetchProvinces, type DistrictOption, type ProvinceOption } from "@/features/reference/api";
import { toUiLabel } from "@/lib/text/uiLabelCase";
import { FORM_HINTS } from "@/lib/validation/fieldLimits";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";

type Props = {
  province: string;
  district: string;
  onProvinceChange: (value: string) => void;
  onDistrictChange: (value: string) => void;
  disabled?: boolean;
  provinceId?: string;
  districtId?: string;
};

export function ProvinceDistrictFields({
  province,
  district,
  onProvinceChange,
  onDistrictChange,
  disabled,
  provinceId = "province",
  districtId = "district",
}: Props) {
  const [provinces, setProvinces] = useState<ProvinceOption[]>([]);
  const [districts, setDistricts] = useState<DistrictOption[]>([]);
  const [loadingProvinces, setLoadingProvinces] = useState(true);
  const [loadingDistricts, setLoadingDistricts] = useState(false);
  const [loadError, setLoadError] = useState("");

  useEffect(() => {
    setLoadingProvinces(true);
    void fetchProvinces()
      .then((rows) => {
        setProvinces(rows);
        setLoadError("");
      })
      .catch(() => setLoadError("Could not load provinces"))
      .finally(() => setLoadingProvinces(false));
  }, []);

  useEffect(() => {
    if (!province) {
      setDistricts([]);
      return;
    }
    setLoadingDistricts(true);
    void fetchDistricts(province)
      .then((rows) => {
        setDistricts(rows);
        setLoadError("");
        if (district && !rows.some((r) => r.name === district)) {
          onDistrictChange("");
        }
      })
      .catch(() => {
        setDistricts([]);
        setLoadError("Could not load districts");
      })
      .finally(() => setLoadingDistricts(false));
  }, [province, district, onDistrictChange]);

  return (
    <div className="grid gap-4">
      <div className="grid gap-2">
        <Label htmlFor={provinceId}>Province *</Label>
        <Select
          value={province || undefined}
          onValueChange={(value) => {
            onProvinceChange(value ?? "");
            onDistrictChange("");
          }}
          disabled={disabled || loadingProvinces}
        >
          <SelectTrigger id={provinceId} className="w-full">
            <SelectValue placeholder={loadingProvinces ? "Loading provinces…" : toUiLabel("Select province")} />
          </SelectTrigger>
          <SelectContent>
            {provinces.map((p) => (
              <SelectItem key={p.name} value={p.name}>
                {p.name}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        <p className="text-xs text-muted-foreground">{toUiLabel(FORM_HINTS.province)}</p>
      </div>
      <div className="grid gap-2">
        <Label htmlFor={districtId}>District *</Label>
        <Select
          value={district || undefined}
          onValueChange={(value) => onDistrictChange(value ?? "")}
          disabled={disabled || !province || loadingDistricts}
        >
          <SelectTrigger id={districtId} className="w-full">
            <SelectValue
              placeholder={
                !province
                  ? toUiLabel("Select a province first")
                  : loadingDistricts
                    ? "Loading districts…"
                    : toUiLabel("Select district")
              }
            />
          </SelectTrigger>
          <SelectContent>
            {districts.map((d) => (
              <SelectItem key={d.name} value={d.name}>
                {d.name}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        <p className="text-xs text-muted-foreground">{toUiLabel("Required for FBR buyer address")}</p>
      </div>
      {loadError ? <p className="text-sm text-destructive">{loadError}</p> : null}
    </div>
  );
}
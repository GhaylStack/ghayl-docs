import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";

// Code 39 narrow/wide patterns for the restricted register alphabet.
const masks: Record<string, number> = {
  "0": 0x034, "1": 0x121, "2": 0x061, "3": 0x160, "4": 0x031,
  "5": 0x130, "6": 0x070, "7": 0x025, "8": 0x124, "9": 0x064,
  I: 0x04c, N: 0x013, O: 0x112, U: 0x181, T: 0x016, "-": 0x085, "*": 0x094,
};

export function Barcode({ value }: { value: string }) {
  const { t } = useTranslation("workflows");
  if (!/^(IN|OUT)-(?:[0-9]{3,}-)?[0-9]{4}-[0-9]{6,}$/.test(value)) return null;
  const bars = [];
  let x = 12;
  for (const symbol of "*" + value + "*") {
    for (let bit = 8; bit >= 0; bit--) {
      const width = masks[symbol] & (1 << bit) ? 3 : 1;
      if (bit % 2 === 0) bars.push(<rect key={x} x={x} y={5} width={width} height={44} />);
      x += width;
    }
    x++;
  }
  return <div>
    <div id="docs-label" className="w-full max-w-sm bg-white text-center text-black" dir="ltr">
      <svg viewBox={"0 0 " + (x + 12) + " 52"} role="img" aria-label={t("docNumber") + " " + value} fill="black">
        {bars}
      </svg>
      <bdi>{value}</bdi>
    </div>
    <Button variant="outline" onClick={() => window.print()}>{t("docPrint")}</Button>
  </div>;
}

/** Words that stay lowercase unless first or last in a label phrase (Chicago-style title case). */
const MINOR_WORDS = new Set([
  "a",
  "an",
  "the",
  "and",
  "but",
  "or",
  "for",
  "nor",
  "on",
  "at",
  "to",
  "from",
  "by",
  "in",
  "of",
  "as",
  "vs",
  "via",
]);

/** Acronyms, codes, and symbols that must not be re-cased. Keys are uppercase. */
const PRESERVED_TOKENS = new Set([
  "FBR",
  "PRA",
  "CNIC",
  "UTC",
  "IRN",
  "HS",
  "MR#",
  "RS",
  "API",
  "GST",
  "CI",
  "ID",
  "QR",
]);

function preserveToken(segment: string): string | null {
  const bare = segment.replace(/[^\w#]/g, "");
  if (!bare) return null;
  const upper = bare.toUpperCase();
  if (PRESERVED_TOKENS.has(upper)) return segment.replace(bare, upper);
  if (/^[A-Z0-9#]{2,}$/.test(bare)) return segment;
  return null;
}

function capitalizeSegment(segment: string, wordIndex: number, wordCount: number): string {
  const preserved = preserveToken(segment);
  if (preserved) return preserved;

  const lower = segment.toLowerCase();
  if (wordIndex > 0 && wordIndex < wordCount - 1 && MINOR_WORDS.has(lower)) {
    return lower;
  }
  if (!lower) return segment;
  return lower.charAt(0).toUpperCase() + lower.slice(1);
}

function capitalizeToken(token: string, wordIndex: number, wordCount: number): string {
  return token
    .split("-")
    .map((part, i, arr) => {
      const idx = wordIndex + (arr.length > 1 ? i * 0.01 : 0);
      return capitalizeSegment(part, Math.floor(idx), wordCount);
    })
    .join("-");
}

/**
 * Formats short UI labels (field labels, column headers, section titles) in title case.
 * Not for full sentences in alert body copy.
 */
export function toUiLabel(text: string): string {
  const input = text.trim();
  if (!input) return input;

  const words = input.split(/\s+/);
  return words
    .map((word, index) => capitalizeToken(word, index, words.length))
    .join(" ");
}
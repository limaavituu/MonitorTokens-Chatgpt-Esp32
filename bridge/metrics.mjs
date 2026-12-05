export function finiteNumber(value) {
  return typeof value === 'number' && Number.isFinite(value) && value >= 0 ? value : null;
}

function windowFields(window, prefix) {
  const used = finiteNumber(window?.usedPercent);
  return {
    [`${prefix}_used_pct`]: used === null ? null : Math.min(100, used),
    [`${prefix}_window_min`]: finiteNumber(window?.windowDurationMins),
    [`${prefix}_resets_at`]: finiteNumber(window?.resetsAt),
  };
}

export function normalizeLimits(result) {
  // Não somar buckets que representam limites diferentes.
  const limits = result?.rateLimitsByLimitId?.codex ?? result?.rateLimits;
  return {
    ...windowFields(limits?.primary, 'primary'),
    ...windowFields(limits?.secondary, 'secondary'),
  };
}

export function normalizeUsage(result, date = new Date()) {
  // Os buckets usam a data fornecida pelo serviço; não inferir zero se ausente.
  const today = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Sao_Paulo', year: 'numeric', month: '2-digit', day: '2-digit',
  }).format(date);
  const bucket = result?.dailyUsageBuckets?.find((item) => item.startDate === today);
  return {
    lifetime_tokens: finiteNumber(result?.summary?.lifetimeTokens),
    today_tokens: finiteNumber(bucket?.tokens),
    token_date: bucket ? today : null,
  };
}

import test from 'node:test';
import assert from 'node:assert/strict';
import { normalizeLimits, normalizeUsage } from './metrics.mjs';

test('ausencia nao vira consumo zero', () => {
  assert.equal(normalizeLimits(null).primary_used_pct, null);
  assert.equal(normalizeUsage(null).today_tokens, null);
});
test('bucket Codex prevalece sem somar limites de outros produtos', () => {
  const result = normalizeLimits({ rateLimits: { primary: { usedPercent: 80 } }, rateLimitsByLimitId: {
    codex: { primary: { usedPercent: 5, windowDurationMins: 10080, resetsAt: 2000000000 } },
    other: { primary: { usedPercent: 90 } },
  } });
  assert.equal(result.primary_used_pct, 5);
  assert.equal(result.primary_window_min, 10080);
  assert.equal(result.secondary_used_pct, null);
});
test('zero e dado valido, valores invalidos sao ausentes', () => {
  assert.equal(normalizeLimits({rateLimits: {primary: {usedPercent: 0}}}).primary_used_pct, 0);
  for (const usedPercent of [-1, '5', NaN, Infinity]) {
    assert.equal(normalizeLimits({rateLimits: {primary: {usedPercent}}}).primary_used_pct, null);
  }
});
test('tokens diarios seguem data de Sao Paulo na virada UTC', () => {
  const usage = { summary: {lifetimeTokens: 123456}, dailyUsageBuckets: [
    { startDate: '2026-12-05', tokens: 1234 }, { startDate: '2026-12-06', tokens: 999 },
  ] };
  const result = normalizeUsage(usage, new Date('2026-12-06T01:00:00Z'));
  assert.equal(result.today_tokens, 1234);
  assert.equal(result.lifetime_tokens, 123456);
  assert.equal(result.token_date, '2026-12-05');
  assert.equal(normalizeUsage(usage, new Date('2026-12-07T12:00:00Z')).today_tokens, null);
});

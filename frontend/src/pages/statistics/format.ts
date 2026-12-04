export const fmt = (value: number | null | undefined, suffix = '') => (value == null ? '—' : `${Number(value.toFixed(2))}${suffix}`)

export const toneFor = (percent: number) => (percent >= 75 ? 'good' : percent >= 40 ? 'warn' : 'bad')

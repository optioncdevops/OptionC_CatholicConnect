/**
 * A simple Advent wreath: a ring with four candles; the candles of the weeks already begun (`week`, 1 to 4) carry a small gold flame, the others stay unlit. Drawn in the theme's colours (primary for the ring and the candles, gold for the
 * flames) with no outside asset; decorative (hidden from assistive technology), the week is also written as text beside it.
 */
export function AdventWreath({ week }: { week: number }) {
  const candles = [24, 48, 76, 100]
  return (
    <svg viewBox="0 0 124 92" className="h-20 w-28" aria-hidden focusable="false">
      <ellipse cx="62" cy="74" rx="54" ry="14" className="fill-none stroke-primary-300 dark:stroke-primary-400/60" strokeWidth="10" strokeLinecap="round" />
      <ellipse cx="62" cy="74" rx="54" ry="14" className="fill-none stroke-primary-100 dark:stroke-primary-500/30" strokeWidth="2" strokeDasharray="2 6" strokeLinecap="round" />
      {candles.map((x, index) => {
        const top = index === 0 || index === 3 ? 44 : 34
        const flame = `M${String(x)} ${String(top - 17)} C${String(x + 7)} ${String(top - 9)} ${String(x + 5)} ${String(top - 3)} ${String(x)} ${String(top - 3)} C${String(x - 5)} ${String(top - 3)} ${String(x - 7)} ${String(top - 9)} ${String(x)} ${String(top - 17)}Z`
        return (
          <g key={x}>
            <rect x={x - 5} y={top} width="10" height={72 - top} rx="2.5" className="fill-primary-500 dark:fill-primary-400" />
            {week > index ? <path d={flame} className="fill-gold-400" /> : null}
          </g>
        )
      })}
    </svg>
  )
}

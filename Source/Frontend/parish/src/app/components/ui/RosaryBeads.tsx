import { cn } from '@app/utilities/cn'

export interface RosaryBeadsProps {
  /** Current step key from `buildRosarySteps` (e.g. `cross`, `openingHailMary1`, `decade2HailMary5`). */
  activeKey?: string
  /** Optional click handler to jump to a step key. */
  onSelectKey?: (key: string) => void
  className?: string
}

interface LoopBead {
  key: string
  x: number
  y: number
  isOurFather: boolean
  order: number
}

const CX = 110
const CY = 104
const RX = 74
const RY = 78
const TOTAL_LOOP_BEADS = 55 // 5 decades * (1 Our Father + 10 Hail Marys)

const buildLoopBeads = (): LoopBead[] => {
  const beads: LoopBead[] = []
  // Start just left of bottom centerpiece (98 deg) and go clockwise around to 442 deg (82 deg).
  const startDeg = 98
  const spanDeg = 344
  for (let i = 0; i < TOTAL_LOOP_BEADS; i += 1) {
    const decade = Math.floor(i / 11) + 1
    const posInDecade = i % 11
    const isOurFather = posInDecade === 0
    const key = isOurFather
      ? `decade${String(decade)}OurFather`
      : `decade${String(decade)}HailMary${String(posInDecade)}`
    const angleRad = ((startDeg + (i / (TOTAL_LOOP_BEADS - 1)) * spanDeg) * Math.PI) / 180
    beads.push({
      key,
      x: Number((CX + RX * Math.cos(angleRad)).toFixed(1)),
      y: Number((CY + RY * Math.sin(angleRad)).toFixed(1)),
      isOurFather,
      order: 6 + i,
    })
  }
  return beads
}

const LOOP_BEADS = buildLoopBeads()

const PENDANT_BEADS: readonly { key: string; y: number; r: number; order: number }[] = [
  { key: 'openingOurFather', y: 248, r: 5.5, order: 2 },
  { key: 'openingHailMary1', y: 233, r: 4, order: 3 },
  { key: 'openingHailMary2', y: 219, r: 4, order: 4 },
  { key: 'openingHailMary3', y: 205, r: 4, order: 5 },
]

const resolveActiveOrder = (key?: string): number => {
  if (!key || key === 'cross' || key === 'creed') return 1
  const pendant = PENDANT_BEADS.find((b) => b.key === key)
  if (pendant) return pendant.order
  if (key === 'openingGloryBe') return 5.5
  const decadeMatch = /^decade([1-5])(Mystery|OurFather|HailMary(\d+)|GloryBe|Fatima)$/.exec(key)
  if (decadeMatch) {
    const d = Number(decadeMatch[1])
    const kind = decadeMatch[2]
    const base = 6 + (d - 1) * 11
    if (kind === 'Mystery' || kind === 'OurFather') return base
    if (kind === 'GloryBe' || kind === 'Fatima') return base + 10.5
    const hm = Number(decadeMatch[3] ?? 1)
    return base + hm
  }
  if (key === 'hailHolyQueen' || key === 'closing') return 61
  return 1
}

/** Interactive SVG rosary beads diagram that highlights the current bead and completed progress. */
export function RosaryBeads({ activeKey, onSelectKey, className }: RosaryBeadsProps) {
  const activeOrder = resolveActiveOrder(activeKey)

  const beadStyle = (order: number, exactKey: string) => {
    const isActive = activeKey === exactKey || (exactKey === 'cross' && activeKey === 'creed') || Math.abs(activeOrder - order) < 0.01
    const isDone = order < activeOrder && !isActive
    return { isActive, isDone }
  }

  const crossActive = activeKey === 'cross' || activeKey === 'creed'

  return (
    <svg
      viewBox="0 0 220 295"
      role="img"
      aria-label="Rosary beads progress"
      className={cn('mx-auto w-full max-w-[300px] select-none', className)}
    >
      {/* Loop chain */}
      <ellipse cx={CX} cy={CY} rx={RX} ry={RY} fill="none" className="stroke-primary-300 dark:stroke-primary-700" strokeWidth="1.5" />
      {/* Pendant chain */}
      <line x1={CX} y1={186} x2={CX} y2={262} className="stroke-primary-300 dark:stroke-primary-700" strokeWidth="1.5" />

      {/* Centerpiece diamond */}
      <polygon
        points={`${String(CX)},178 ${String(CX + 8)},186 ${String(CX)},194 ${String(CX - 8)},186`}
        className={cn(
          'stroke-primary-700 dark:stroke-primary-400 transition-colors',
          activeOrder >= 61 || activeKey === 'openingGloryBe'
            ? 'fill-primary-600 dark:fill-primary-400'
            : 'fill-surface',
        )}
        strokeWidth="1.75"
      />

      {/* Loop beads (5 decades) */}
      {LOOP_BEADS.map((bead) => {
        const { isActive, isDone } = beadStyle(bead.order, bead.key)
        return (
          <g
            key={bead.key}
            className={onSelectKey ? 'cursor-pointer' : undefined}
            onClick={() => { onSelectKey?.(bead.key) }}
          >
            {isActive ? (
              <circle
                cx={bead.x}
                cy={bead.y}
                r={bead.isOurFather ? 8.5 : 7}
                className="fill-gold-400/40"
              />
            ) : null}
            <circle
              cx={bead.x}
              cy={bead.y}
              r={bead.isOurFather ? 5.5 : 4}
              strokeWidth="1.6"
              className={cn(
                'transition-colors',
                isActive
                  ? 'fill-gold-500 stroke-gold-600'
                  : isDone
                    ? 'fill-primary-200 stroke-primary-700 dark:fill-primary-800 dark:stroke-primary-400'
                    : 'fill-surface stroke-primary-700 dark:stroke-primary-400',
              )}
            />
          </g>
        )
      })}

      {/* Pendant beads */}
      {PENDANT_BEADS.map((bead) => {
        const { isActive, isDone } = beadStyle(bead.order, bead.key)
        return (
          <g
            key={bead.key}
            className={onSelectKey ? 'cursor-pointer' : undefined}
            onClick={() => { onSelectKey?.(bead.key) }}
          >
            {isActive ? (
              <circle cx={CX} cy={bead.y} r={bead.r + 3} className="fill-gold-400/40" />
            ) : null}
            <circle
              cx={CX}
              cy={bead.y}
              r={bead.r}
              strokeWidth="1.6"
              className={cn(
                'transition-colors',
                isActive
                  ? 'fill-gold-500 stroke-gold-600'
                  : isDone
                    ? 'fill-primary-200 stroke-primary-700 dark:fill-primary-800 dark:stroke-primary-400'
                    : 'fill-surface stroke-primary-700 dark:stroke-primary-400',
              )}
            />
          </g>
        )
      })}

      {/* Gold Crucifix */}
      <g
        className={onSelectKey ? 'cursor-pointer' : undefined}
        onClick={() => { onSelectKey?.('cross') }}
      >
        {crossActive ? (
          <circle cx={CX} cy={274} r={14} className="fill-gold-400/25" />
        ) : null}
        <rect x={CX - 2.25} y={261} width={4.5} height={27} rx={1.2} className="fill-gold-500" />
        <rect x={CX - 8.5} y={267} width={17} height={4.5} rx={1.2} className="fill-gold-500" />
      </g>
    </svg>
  )
}

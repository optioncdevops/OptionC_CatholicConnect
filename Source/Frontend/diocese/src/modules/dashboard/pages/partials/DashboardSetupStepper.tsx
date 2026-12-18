import { useState } from 'react'
import { ChevronDown, ChevronRight, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Button, Icon } from '@app/components/ui'
import { Card, CardCell, ProgressRing, StepTrack, type StepTrackItem } from '@app/components/workspace'
import type { DashboardSetupStep } from '../../types/Dashboard.types'

export interface DashboardSetupStepperProps {
  steps: DashboardSetupStep[]
  /** The role may add the records the steps ask for (hides the Add buttons otherwise). */
  canAdd: boolean
}

/** The key under which the browser remembers whether the person opened the setup steps (a convenience only: the card works without it). */
const OPEN_KEY = 'diocese.dashboard.setup.open'

/** The remembered choice, or the default: open while nothing is done yet, collapsed once the diocese has begun. */
const readOpen = (fallback: boolean): boolean => {
  try {
    const stored = window.localStorage.getItem(OPEN_KEY)
    return stored === null ? fallback : stored === '1'
  } catch {
    return fallback
  }
}

/** Remembers the choice; a browser that refuses storage simply forgets it. */
const writeOpen = (open: boolean): void => {
  try {
    window.localStorage.setItem(OPEN_KEY, open ? '1' : '0')
  } catch {
    // Storage is blocked: the card still works for this visit.
  }
}

/**
 * Diocese Setup as one compact card: a progress ring (how many steps are done), the next step, its Add button and Show Steps / Hide Steps. Open, the four numbered steps
 * appear under it (a done step a green tick, the first open one highlighted). It starts open while nothing is done and collapsed afterwards, and remembers the choice.
 * The caller shows it only while a step is open.
 */
export function DashboardSetupStepper({ steps, canAdd }: DashboardSetupStepperProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const done = steps.filter((step) => step.done).length
  const [open, setOpen] = useState(() => readOpen(done === 0))
  //#endregion

  //#region Handlers
  const handleToggle = () => {
    writeOpen(!open)
    setOpen(!open)
  }
  //#endregion

  //#region Render
  const next = steps.find((step) => !step.done)
  const items: StepTrackItem[] = steps.map((step) => ({
    key: step.key,
    label: step.label,
    state: step.done ? 'done' : step.key === next?.key ? 'next' : 'todo',
    // The next step's Add button is already in the card header, so the track shows an action only for the later open steps.
    action: step.done || !canAdd || step.key === next?.key ? undefined : <Button id={`btnSetup${step.key}`} size="md" variant="outline" startIcon={<Icon as={Plus} size="sm" />} onClick={() => { void navigate(step.to) }}>{step.action}</Button>,
  }))
  return (
    <CardCell span="12">
      <Card
        id="crdDashboardSetup"
        title="Complete your diocese setup"
        description={next ? `${String(done)} of ${String(steps.length)} steps completed. Next: ${next.label.toLowerCase()}.` : 'Setup is complete.'}
        leading={<ProgressRing value={done} max={steps.length} label={`${String(done)}/${String(steps.length)}`} description={`${String(done)} of ${String(steps.length)} setup steps done`} />}
        compact
        actions={(
          <>
            {next && canAdd ? <Button id={`btnSetupNext${next.key}`} variant="primary" startIcon={<Icon as={Plus} size="sm" />} onClick={() => { void navigate(next.to) }}>{next.action}</Button> : null}
            <Button id="btnToggleSetup" variant="outline" aria-expanded={open} aria-controls="stepsDashboardSetup" endIcon={<Icon as={open ? ChevronDown : ChevronRight} size="sm" />} onClick={handleToggle}>{open ? 'Hide Steps' : 'Show Steps'}</Button>
          </>
        )}
      >
        {open ? <StepTrack id="stepsDashboardSetup" label="Diocese Setup Steps" steps={items} /> : null}
      </Card>
    </CardCell>
  )
  //#endregion
}
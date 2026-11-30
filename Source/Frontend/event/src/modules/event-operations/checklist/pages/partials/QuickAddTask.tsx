import { useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { TextField } from '@app/components/form'
import { FilterAction, Row } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useCreateTask } from '../../hooks/useChecklist'
import { toQuickInput } from '../../utils/checklistUtils'
import { CHECKLIST_FIELD_LIMITS, validateTaskTitle } from '../../validators/Checklist.validator'

export interface QuickAddTaskProps {
  eventId: number
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/** The quick add box: a task name and Add, which saves a pending task with only a name (the dialog sets the due date, category and assignee). */
export function QuickAddTask({ eventId, pageTitle }: QuickAddTaskProps) {
  //#region Hooks
  const create = useCreateTask()
  //#endregion

  //#region States
  const [title, setTitle] = useState('')
  const [error, setError] = useState<string>()
  //#endregion

  //#region Handlers
  const add = () => {
    const problem = validateTaskTitle(title)
    setError(problem)
    if (problem) return
    create.mutate({ eventId, input: toQuickInput(title) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setTitle('') },
      onError: (e) => { setError(errorMessage(e)); notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Row gap={3} align="end">
      <TextField
        id="txtQuickTaskTitle"
        label="Quick Add Task"
        placeholder="Enter task name"
        value={title}
        maxLength={CHECKLIST_FIELD_LIMITS.title}
        error={error}
        onChange={(e) => { setTitle(e.target.value); setError(undefined) }}
        onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); add() } }}
      />
      <FilterAction>
        <Button id="btnQuickAddTask" startIcon={<Icon as={Plus} />} loading={create.isPending} onClick={add}>Add</Button>
      </FilterAction>
    </Row>
  )
  //#endregion
}

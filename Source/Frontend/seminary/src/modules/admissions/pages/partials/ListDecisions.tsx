import { useEffect } from 'react'
import { notify } from '@app/components/feedback'
import { useApplication } from '../../hooks/useAdmissions'
import { AcceptModal, ReturnModal } from './DecisionModals'

const TITLE = 'Admissions'

/** What a row icon of the list asks for: the application and the decision. */
export interface ListDecisionTarget {
  id: number
  kind: 'accept' | 'return'
}

/**
 * Accept and Return from the list: the application of the clicked row is read, then the same confirmation dialogs as the Review Application page open (Accept asks for the start
 * date, the starting stage and the year level; Return asks for the reason). A person without the Formation Decisions group is told so and nothing opens (the API checks it again).
 */
export function ListDecisions({ target, onClose }: { target: ListDecisionTarget | null; onClose: () => void }) {
  //#region Hooks
  const { data: detail } = useApplication(target?.id)
  const application = detail?.application
  const blocked = target !== null && application !== undefined && !application.canDecide
  //#endregion

  //#region Effects
  useEffect(() => {
    if (blocked) {
      notify.warning(TITLE, 'Accept And Return Need The Formation Decisions Group.')
      onClose()
    }
  }, [blocked, onClose])
  //#endregion

  //#region Render
  if (!target || !application || !application.canDecide) return null
  return (
    <>
      <AcceptModal application={application} open={target.kind === 'accept'} onClose={onClose} />
      <ReturnModal application={application} open={target.kind === 'return'} onClose={onClose} />
    </>
  )
  //#endregion
}
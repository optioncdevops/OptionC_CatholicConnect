import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { BookOpenText, Eye, Mail, Plus, Send, Trash2, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, EmptyState, Icon, Modal, SecondaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { formatDate, formatLongDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCommunicationAction, usePastorPosts, usePastorPostSummary } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { PastorPostFormValues, PastorPostRow } from '../../types/CommunicationCenter.types'
import { COMMUNICATION_PAGE_SIZE, EMPTY_PASTOR_POST, PASTOR_POST_TYPE_OPTIONS, postParagraphs, toPastorPostInput } from '../../utils/communicationCenterUtils'
import { PASTOR_POST_LIMITS, pastorPostSchema } from '../../validators/CommunicationCenter.validator'

const LETTERS = { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE, postType: 1 } as const
const BULLETINS = { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE, postType: 2 } as const

/**
 * Pastor letters and parish newsletters (post type 2, called bulletins in the API; Parish API `GetPastorPosts`, script 861) in two cards (owner request 2026-12-14), opened in a dialog. Parish office staff (`canPublish`) also publish and remove
 * them; members only read them and can reply to a letter through a new message to the parish office.
 */
export default function PastorBulletinTab({ pageTitle, onReply }: { pageTitle: string; onReply: () => void }) {
  //#region Hooks
  const letters = usePastorPosts(LETTERS)
  const bulletins = usePastorPosts(BULLETINS)
  const summary = usePastorPostSummary()
  const save = useCommunicationAction(communicationCenterService.savePastorPost)
  const remove = useCommunicationAction(communicationCenterService.deletePastorPost)
  //#endregion

  //#region States
  const [open, setOpen] = useState<PastorPostRow | null>(null)
  const [toDelete, setToDelete] = useState<PastorPostRow | null>(null)
  const [publishing, setPublishing] = useState(false)
  const [formError, setFormError] = useState<string>()
  const canPublish = summary.data?.canPublish ?? false
  //#endregion

  /** The rows of one card: title, author, date, summary and a Read / View button. */
  const postItems = (posts: readonly PastorPostRow[]) => posts.map((post) => ({
    id: String(post.id),
    primary: post.title,
    secondary: [`By ${post.authorName}`, formatDate(post.publishedAt), post.summary].filter(Boolean).join(' · '),
    leading: <Icon as={post.postType === 2 ? BookOpenText : Mail} />,
    action: <Button id={`btnViewPost${String(post.id)}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { setOpen(post) }}>{post.postType === 2 ? 'View' : 'Read'}</Button>,
  }))

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<PastorPostFormValues>({ resolver: zodResolver(pastorPostSchema), defaultValues: EMPTY_PASTOR_POST })
  //#endregion

  //#region Handlers
  const openPublish = () => { reset(EMPTY_PASTOR_POST); setFormError(undefined); setPublishing(true) }

  const handleValid = async (values: PastorPostFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toPastorPostInput(values)))
      setPublishing(false)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PastorPostFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const confirmDelete = async () => {
    if (!toDelete) return
    try {
      notify.result(pageTitle, await remove.mutateAsync(toDelete.id))
      setToDelete(null)
      setOpen(null)
    } catch (e) {
      notify.error(pageTitle, errorMessage(e))
    }
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      {canPublish && (
        <Row justify="end">
          <Button id="btnPublishPost" startIcon={<Icon as={Plus} />} onClick={openPublish}>Publish</Button>
        </Row>
      )}
      <Grid cols={2} align="start">
      <SecondaryCard id="cardPastorMessages" title="Pastor Messages" description="Letters of the pastor to the parish, newest first">
        {letters.isLoading && <Skeleton height="lg" />}
        {!letters.isLoading && (letters.data?.items.length ?? 0) === 0 && <EmptyState compact title="No Pastor Messages Yet" description="Letters of the pastor will appear here." icon={<Icon as={Mail} />} />}
        {(letters.data?.items.length ?? 0) > 0 && <RowList id="rowPastorMessage" items={postItems(letters.data?.items ?? [])} />}
      </SecondaryCard>

      <SecondaryCard id="cardParishNewsletters" title="Parish Newsletters" description="Newsletters published for the parish, newest first">
        {bulletins.isLoading && <Skeleton height="lg" />}
        {!bulletins.isLoading && (bulletins.data?.items.length ?? 0) === 0 && <EmptyState compact title="No Newsletters Yet" description="Parish newsletters will appear here." icon={<Icon as={BookOpenText} />} />}
        {(bulletins.data?.items.length ?? 0) > 0 && <RowList id="rowParishNewsletter" items={postItems(bulletins.data?.items ?? [])} />}
      </SecondaryCard>
      </Grid>

      <Modal
        id="dlgPastorPost"
        open={open !== null}
        onClose={() => { setOpen(null) }}
        title={open ? (open.postType === 2 ? `Newsletter: ${open.title}` : open.title) : ''}
        description={open ? `${open.authorName}, ${formatLongDate(open.publishedAt)}` : undefined}
        size="lg"
        footer={(
          <Row justify="center" gap={2}>
            {open?.postType === 1 && <Button id="btnReplyToPastor" startIcon={<Icon as={Send} />} onClick={() => { setOpen(null); onReply() }}>Reply To The Parish Office</Button>}
            {canPublish && open && <Button id="btnDeletePost" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(open) }}>Delete</Button>}
            <Button id="btnClosePost" variant="outline" onClick={() => { setOpen(null) }}>Cancel</Button>
          </Row>
        )}
      >
        <Stack gap={3}>
          {open && postParagraphs(open.body).map((p, i) => <Text key={i} size="md">{p}</Text>)}
        </Stack>
      </Modal>

      <Modal id="dlgPublishPost" open={publishing} onClose={() => { setPublishing(false) }} title="Publish" description="A pastor letter or a parish newsletter for everyone in the parish" size="lg">
        <Form id="formPastorPost" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
          <FormSelect control={control} id="ddlPostType" name="postType" label="Type" required options={[...PASTOR_POST_TYPE_OPTIONS]} />
          <FormTextField control={control} id="txtPostTitle" name="title" label="Title" required placeholder="Enter title" maxLength={PASTOR_POST_LIMITS.title} />
          <FormTextField control={control} id="txtPostSummary" name="summary" label="Summary" placeholder="One line shown in the list" maxLength={PASTOR_POST_LIMITS.summary} />
          <FormTextarea control={control} id="txtaPostBody" name="body" label="Text" required placeholder="Leave a blank line between paragraphs" rows={10} maxLength={PASTOR_POST_LIMITS.body} showCount />
          <Row justify="end" gap={2}>
            <Button id="btnCancelPost" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setPublishing(false) }} disabled={isSubmitting}>Cancel</Button>
            <Button id="btnSavePost" type="submit" startIcon={<Icon as={Send} />} loading={isSubmitting}>Publish</Button>
          </Row>
        </Form>
      </Modal>

      <ConfirmDialog
        id="dlgDeletePost"
        open={toDelete !== null}
        title={toDelete?.postType === 2 ? 'Delete Newsletter' : 'Delete Letter'}
        message={`Are you sure to delete this ${toDelete?.postType === 2 ? 'newsletter' : 'letter'}? It will no longer be shown to the parish.`}
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={() => { void confirmDelete() }}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}

import { PrimaryCard } from '@app/components/ui'
import { Grid, Show } from '@app/components/layout'
import { PUBLIC_FILE_KIND, type PublicEventDetail } from '../../types/PublicEvent.types'
import { PublicEventImage } from './PublicEventImage'

export interface EventPhotoGalleryProps {
  event: PublicEventDetail
}

/** The latest photos of the event (the API sends the newest 50 and none when the Photo Gallery module is off). */
export function EventPhotoGallery({ event }: EventPhotoGalleryProps) {
  //#region Render
  return (
    <Show when={event.photos.length > 0}>
      <PrimaryCard title="Photo Gallery">
        <Grid cols={4}>
          {event.photos.map((photo) => (
            <PublicEventImage key={photo.id} id={`imgPhoto${String(photo.id)}`} eventId={event.id} kind={PUBLIC_FILE_KIND.photo} fileId={photo.id} alt={event.name} />
          ))}
        </Grid>
      </PrimaryCard>
    </Show>
  )
  //#endregion
}

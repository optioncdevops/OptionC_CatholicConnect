import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useFuneralCertificate } from '../hooks/useFunerals'
import { funeralFullName, funeralIdFromState, funeralIssuedText, funeralLetterhead, funeralRegisterReference } from '../utils/funeralUtils'

const PAGE_TITLE = 'Death And Burial Certificate'

/**
 * The death and burial certificate (`/funeral-certificate`, the id in `location.state`; legacy "View", the RDLC "Death and Burial Certificate"): the parish
 * letterhead with its logo, the deceased, the death, the funeral and the burial, and the signature line of the parish priest, printed by the browser (decision
 * P29). Nothing is stored; the API reads the entry with the scope of the register, so a parishioner prints the own family's certificates only.
 */
export default function FuneralCertificatePage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = funeralIdFromState(location.state)
  const certificate = useFuneralCertificate(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/funerals" replace />
  if (certificate.isLoading) return <PageSpinner />
  if (certificate.error || !certificate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(certificate.error)}</Alert>

  const { entry, parish, issuedOn } = certificate.data

  return (
    <PrintableDocument
      id="docFuneralCertificate"
      printButtonId="btnPrintCertificate"
      actions={<Button id="btnBackToFunerals" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/funerals') }}>Back</Button>}
      title="Certificate Of Death And Burial"
      letterhead={funeralLetterhead(certificate.data)}
      logoSrc={toImageDataUrl(parish.logo, parish.logoContentType)}
      logoAlt={parish.parishName}
      intro="This is to certify that, according to the burial register of this parish, the person named below was buried with the rites of the Catholic Church."
      fields={[
        { id: 'txtCertificateName', label: 'Name', value: funeralFullName(entry) },
        { id: 'txtCertificateSpouse', label: 'Spouse', value: entry.spouseName },
        { id: 'txtCertificateDeathDate', label: 'Date Of Death', value: formatDate(entry.dateOfDeath) },
        { id: 'txtCertificatePlaceOfDeath', label: 'Place Of Death', value: entry.placeOfDeath },
        { id: 'txtCertificateCause', label: 'Cause Of Death', value: entry.causeOfDeath },
        { id: 'txtCertificatePlace', label: 'Place Of Funeral', value: entry.place },
        { id: 'txtCertificateBurialDate', label: 'Date Of Burial', value: formatDate(entry.burialDate) },
        { id: 'txtCertificateBurialPlace', label: 'Burial Place', value: entry.burialPlace },
        { id: 'txtCertificateMinister', label: 'Minister', value: entry.ministerName },
        { id: 'txtCertificateCode', label: 'Funeral Code', value: entry.code },
        { id: 'txtCertificateRegister', label: 'Register', value: funeralRegisterReference(entry) },
      ]}
      notes={entry.notations}
      notesLabel="Notations"
      issued={funeralIssuedText(issuedOn)}
      signatures={[{ id: 'txtSignaturePastor', label: 'Parish Priest', name: parish.pastorName ?? undefined, imageSrc: toImageDataUrl(parish.pastorSignature, parish.pastorSignatureContentType), imageAlt: 'Parish Priest Signature' }, { id: 'txtSignatureSeal', label: 'Parish Seal' }]}
    />
  )
  //#endregion
}

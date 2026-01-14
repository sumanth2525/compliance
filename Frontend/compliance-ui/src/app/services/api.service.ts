import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_BASE_URL = 'https://localhost:7000/api';

export interface CustomerProfile {
  customerId: number;
  customerNumber: string;
  firstName: string;
  lastName: string;
  email?: string;
  phone?: string;
  address1?: string;
  city?: string;
  state?: string;
  zipCode?: string;
  status: string;
  riskScore?: number;
  lastAdverseMediaAt?: string;
  modifiedAt: string;
}

export interface AdverseMediaEvent {
  eventId: number;
  externalEventId: string;
  customerNumber: string;
  eventType: string;
  severity: string;
  headline?: string;
  source?: string;
  eventDate?: string;
  rawPayload?: string;
  receivedAt: string;
}

export interface EtlRunLog {
  runId: number;
  processName: string;
  startedAt: string;
  endedAt?: string;
  status: string;
  rowsRead: number;
  rowsStaged: number;
  rowsMerged: number;
  errorMessage?: string;
}

@Injectable({
  providedIn: 'root'
})
export class ApiService {
  constructor(private http: HttpClient) {}

  // Customer Profiles
  searchCustomerProfiles(search?: string): Observable<CustomerProfile[]> {
    let params = new HttpParams();
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<CustomerProfile[]>(`${API_BASE_URL}/customerprofiles`, { params });
  }

  getCustomerProfile(customerNumber: string): Observable<CustomerProfile> {
    return this.http.get<CustomerProfile>(`${API_BASE_URL}/customerprofiles/${customerNumber}`);
  }

  getAdverseMediaEvents(customerNumber: string): Observable<AdverseMediaEvent[]> {
    return this.http.get<AdverseMediaEvent[]>(`${API_BASE_URL}/customerprofiles/${customerNumber}/adverse-media`);
  }

  updateCustomerProfile(customerNumber: string, updates: Partial<CustomerProfile>): Observable<CustomerProfile> {
    return this.http.put<CustomerProfile>(`${API_BASE_URL}/customerprofiles/${customerNumber}`, updates);
  }

  // Datagen ETL
  runCustomerProfilesSync(): Observable<any> {
    return this.http.post(`${API_BASE_URL}/datagen/run-customerprofiles`, {});
  }

  getEtlRunHistory(): Observable<EtlRunLog[]> {
    return this.http.get<EtlRunLog[]>(`${API_BASE_URL}/datagen/runs`);
  }
}


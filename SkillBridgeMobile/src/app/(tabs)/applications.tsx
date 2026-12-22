import React, { useCallback, useEffect, useState } from 'react';
import {
  ActivityIndicator,
  FlatList,
  RefreshControl,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
} from 'react-native';
import { router, useFocusEffect } from 'expo-router';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ApplicationItem, getMyApplications } from '../../lib/auth';

export default function ApplicationsScreen() {
  const [applications, setApplications] = useState<ApplicationItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');

  const loadApplications = async (refresh = false) => {
    try {
      if (refresh) setRefreshing(true);
      else setLoading(true);

      setError('');
      const data = await getMyApplications();
      setApplications(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Impossible de charger les candidatures.');
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  };

  useFocusEffect(
    useCallback(() => {
      loadApplications();
    }, [])
  );

  const getStatus = (status: string) => {
    switch (status) {
      case 'Accepted':
        return { label: 'Acceptée', color: '#16865B', background: '#E5F7EF' };
      case 'Rejected':
        return { label: 'Refusée', color: '#D34C5B', background: '#FCEBED' };
      default:
        return { label: 'En attente', color: '#B7791F', background: '#FFF5DD' };
    }
  };

  const formatDate = (value: string) => {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return 'Date indisponible';
    return date.toLocaleDateString('fr-FR');
  };

  const renderApplication = ({ item }: { item: ApplicationItem }) => {
    const status = getStatus(item.status);

    return (
      <View style={styles.card}>
        <View style={styles.cardHeader}>
          <View style={styles.projectIcon}>
            <Text style={styles.projectIconText}>P</Text>
          </View>
          <View style={styles.projectInfo}>
            <Text style={styles.projectTitle}>{item.projectTitle}</Text>
            <Text style={styles.owner}>Publié par {item.ownerName}</Text>
          </View>
        </View>

        <Text style={styles.description} numberOfLines={3}>
          {item.projectDescription}
        </Text>

        <View style={styles.separator} />

        <Text style={styles.label}>LETTRE DE MOTIVATION</Text>
        <Text style={styles.coverLetter}>
          {item.coverLetter?.trim() || 'Aucune lettre de motivation renseignée.'}
        </Text>

        <View style={styles.footer}>
          <View>
            <Text style={styles.dateLabel}>Date de candidature</Text>
            <Text style={styles.date}>{formatDate(item.appliedAt)}</Text>
          </View>

          <View style={[styles.statusBadge, { backgroundColor: status.background }]}>
            <Text style={[styles.statusText, { color: status.color }]}>
              {status.label}
            </Text>
          </View>
        </View>
      </View>
    );
  };

  return (
    <SafeAreaView style={styles.safe}>
      <View style={styles.container}>
        <View style={styles.header}>
          <TouchableOpacity style={styles.backButton} onPress={() => router.replace('/dashboard')}>
            <Text style={styles.backText}>‹</Text>
          </TouchableOpacity>
          <View style={styles.headerText}>
            <Text style={styles.title}>Mes candidatures</Text>
            <Text style={styles.subtitle}>Suivez l'évolution de vos demandes</Text>
          </View>
        </View>

        <View style={styles.countCard}>
          <Text style={styles.count}>{applications.length}</Text>
          <Text style={styles.countLabel}>Candidature(s) envoyée(s)</Text>
        </View>

        {loading ? (
          <View style={styles.center}>
            <ActivityIndicator size="large" color="#6D7FE8" />
            <Text style={styles.loadingText}>Chargement des candidatures...</Text>
          </View>
        ) : error ? (
          <View style={styles.center}>
            <Text style={styles.errorText}>{error}</Text>
            <TouchableOpacity style={styles.retryButton} onPress={() => loadApplications()}>
              <Text style={styles.retryText}>Réessayer</Text>
            </TouchableOpacity>
          </View>
        ) : (
          <FlatList
            data={applications}
            keyExtractor={item => String(item.applicationId)}
            renderItem={renderApplication}
            contentContainerStyle={applications.length === 0 ? styles.emptyList : styles.list}
            refreshControl={
              <RefreshControl
                refreshing={refreshing}
                onRefresh={() => loadApplications(true)}
                tintColor="#6D7FE8"
              />
            }
            ListEmptyComponent={
              <View style={styles.empty}>
                <Text style={styles.emptyIcon}>✉</Text>
                <Text style={styles.emptyTitle}>Aucune candidature</Text>
                <Text style={styles.emptyText}>
                  Explore les projets disponibles et envoie ta première candidature.
                </Text>
                <TouchableOpacity style={styles.exploreButton} onPress={() => router.push('/explore')}>
                  <Text style={styles.exploreButtonText}>Explorer les projets</Text>
                </TouchableOpacity>
              </View>
            }
          />
        )}
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: '#F8F9FF' },
  container: { flex: 1, paddingHorizontal: 20, paddingTop: 15 },
  header: { flexDirection: 'row', alignItems: 'center', marginBottom: 22 },
  backButton: { width: 42, height: 42, borderRadius: 14, backgroundColor: '#FFFFFF', alignItems: 'center', justifyContent: 'center', marginRight: 12, borderWidth: 1, borderColor: '#ECEEFF' },
  backText: { color: '#5969D8', fontSize: 30, lineHeight: 34 },
  headerText: { flex: 1 },
  title: { color: '#202944', fontSize: 23, fontWeight: '900' },
  subtitle: { color: '#9299AB', fontSize: 12, marginTop: 3 },
  countCard: { backgroundColor: '#EEF0FF', borderRadius: 18, padding: 17, flexDirection: 'row', alignItems: 'center', marginBottom: 18 },
  count: { color: '#6D7FE8', fontSize: 28, fontWeight: '900', marginRight: 12 },
  countLabel: { color: '#59658D', fontSize: 14, fontWeight: '700' },
  list: { paddingBottom: 25 },
  card: { backgroundColor: '#FFFFFF', borderRadius: 19, padding: 17, marginBottom: 14, borderWidth: 1, borderColor: '#ECEEFF' },
  cardHeader: { flexDirection: 'row', alignItems: 'center' },
  projectIcon: { width: 42, height: 42, borderRadius: 13, backgroundColor: '#EDEBFF', alignItems: 'center', justifyContent: 'center', marginRight: 11 },
  projectIconText: { color: '#8870E6', fontSize: 20, fontWeight: '900' },
  projectInfo: { flex: 1 },
  projectTitle: { color: '#27314D', fontSize: 16, fontWeight: '900' },
  owner: { color: '#9299AB', fontSize: 12, marginTop: 4 },
  description: { color: '#737D94', fontSize: 13, lineHeight: 20, marginTop: 15 },
  separator: { height: 1, backgroundColor: '#F0F1F8', marginVertical: 14 },
  label: { color: '#8870E6', fontSize: 10, fontWeight: '900', letterSpacing: 1 },
  coverLetter: { color: '#59647C', fontSize: 13, lineHeight: 19, marginTop: 7 },
  footer: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', marginTop: 17 },
  dateLabel: { color: '#A0A6B5', fontSize: 10 },
  date: { color: '#566078', fontSize: 12, fontWeight: '700', marginTop: 4 },
  statusBadge: { borderRadius: 20, paddingHorizontal: 12, paddingVertical: 7 },
  statusText: { fontSize: 11, fontWeight: '900' },
  center: { flex: 1, alignItems: 'center', justifyContent: 'center', padding: 25 },
  loadingText: { color: '#9299AB', marginTop: 12 },
  errorText: { color: '#D34C5B', textAlign: 'center', lineHeight: 20 },
  retryButton: { marginTop: 15, backgroundColor: '#6D7FE8', borderRadius: 12, paddingHorizontal: 22, paddingVertical: 11 },
  retryText: { color: '#FFFFFF', fontWeight: '800' },
  emptyList: { flexGrow: 1, justifyContent: 'center' },
  empty: { alignItems: 'center', padding: 25 },
  emptyIcon: { fontSize: 42, color: '#8870E6', marginBottom: 12 },
  emptyTitle: { color: '#27314D', fontSize: 19, fontWeight: '900' },
  emptyText: { color: '#9299AB', fontSize: 13, textAlign: 'center', lineHeight: 20, marginTop: 8 },
  exploreButton: { backgroundColor: '#6D7FE8', borderRadius: 13, paddingHorizontal: 20, paddingVertical: 13, marginTop: 18 },
  exploreButtonText: { color: '#FFFFFF', fontWeight: '800', fontSize: 13 },
});
